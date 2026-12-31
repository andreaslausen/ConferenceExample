using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ConferenceExample.EventStore;

/// <summary>
/// Delivers the events in the outbox to the subscribers (at least once). It starts by working
/// through everything that is still pending — events committed before a crash or restart — and
/// then keeps going as new entries are signalled, with a periodic poll as a safety net.
///
/// Ordering: entries are delivered in the order they were written, and the entries of one
/// aggregate strictly by version. An entry is marked as delivered only after every subscriber has
/// handled it. If one fails, it is retried with a growing delay and the later entries of the same
/// aggregate wait for it, while other aggregates carry on. Nothing is dropped; a permanently
/// failing event shows up as repeated error logs (see <see cref="DeliveryFailure"/>) and as an entry with <c>Attempts</c> and
/// <c>LastError</c> in the outbox collection.
///
/// Run one dispatcher per outbox at a time: two would both deliver the same entries and lose the
/// ordering. Domain and integration events have a dispatcher each, so neither holds up the other.
/// </summary>
public partial class OutboxDispatcher : BackgroundService
{
    private const int BatchSize = 100;
    private const int MaxErrorLength = 4000;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan BaseRetryDelay = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromSeconds(30);

    private readonly MongoDbOutbox _outbox;
    private readonly IEventBus _eventBus;
    private readonly ILogger _logger;

    public OutboxDispatcher(
        MongoDbOutbox outbox,
        IEventBus eventBus,
        ILogger<OutboxDispatcher> logger
    )
        : this(outbox, eventBus, (ILogger)logger) { }

    protected OutboxDispatcher(MongoDbOutbox outbox, IEventBus eventBus, ILogger logger)
    {
        _outbox = outbox;
        _eventBus = eventBus;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(_logger);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var attempted = await DispatchPending(stoppingToken);
                if (attempted > 0)
                {
                    // There may be more waiting, the handlers may even have queued more, and after
                    // a failure the next batch leaves that aggregate out and reaches further.
                    continue;
                }

                await _outbox.WaitForSignal(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // The outbox itself could not be read or updated (e.g. MongoDB is unreachable).
                LogDispatchFailed(_logger, ex);
                await Task.Delay(PollInterval, stoppingToken);
            }
        }
    }

    private async Task<int> DispatchPending(CancellationToken cancellationToken)
    {
        var pending = await _outbox.GetDue(BatchSize, cancellationToken);
        if (pending.Count == 0)
        {
            return 0;
        }

        // Per aggregate, the versions still to go in this pass, lowest first.
        var versionsToGo = pending
            .GroupBy(e => e.AggregateId)
            .ToDictionary(
                group => group.Key,
                group => new Queue<long>(group.Select(e => e.Version).Order())
            );
        var blocked = new HashSet<Guid>();
        var attempted = 0;

        foreach (var entry in pending)
        {
            if (blocked.Contains(entry.AggregateId))
            {
                continue;
            }

            if (versionsToGo[entry.AggregateId].Peek() != entry.Version)
            {
                // A lower version of this aggregate is further down the batch; it goes first and
                // this one is picked up in the next pass.
                continue;
            }

            attempted++;
            try
            {
                await _eventBus.Dispatch(entry.ToStoredEvent(), cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                blocked.Add(entry.AggregateId);
                await RecordFailure(entry, ex, cancellationToken);
                continue;
            }

            await _outbox.MarkDispatched(entry.Id, cancellationToken);
            LogDelivered(
                _logger,
                entry.EventType,
                entry.Id,
                entry.AggregateId,
                entry.Version,
                entry.Attempts + 1
            );
            versionsToGo[entry.AggregateId].Dequeue();
        }

        return attempted;
    }

    private async Task RecordFailure(
        OutboxEntry entry,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var attempts = entry.Attempts + 1;
        var delay = TimeSpan.FromTicks(
            Math.Min(MaxRetryDelay.Ticks, BaseRetryDelay.Ticks * (1L << Math.Min(attempts - 1, 16)))
        );

        LogDeliveryFailed(
            _logger,
            DeliveryFailure.LevelOf(exception, attempts),
            exception,
            entry.EventType,
            entry.Id,
            entry.AggregateId,
            entry.Version,
            attempts,
            delay.TotalSeconds
        );

        await _outbox.MarkFailed(
            entry.Id,
            attempts,
            DateTimeOffset.UtcNow + delay,
            Truncate(exception.ToString()),
            cancellationToken
        );
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Outbox dispatcher started")]
    private static partial void LogStarted(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Delivered {EventType} {StoredEventId} (aggregate {AggregateId}, version {Version}) on attempt {Attempt}"
    )]
    private static partial void LogDelivered(
        ILogger logger,
        string eventType,
        Guid storedEventId,
        Guid aggregateId,
        long version,
        int attempt
    );

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox dispatch failed; retrying.")]
    private static partial void LogDispatchFailed(ILogger logger, Exception exception);

    [LoggerMessage(
        Message = "Delivery of {EventType} {StoredEventId} (aggregate {AggregateId}, version {Version}) failed on attempt {Attempts}; retrying in {DelaySeconds:0.0} s."
    )]
    private static partial void LogDeliveryFailed(
        ILogger logger,
        LogLevel level,
        Exception exception,
        string eventType,
        Guid storedEventId,
        Guid aggregateId,
        long version,
        int attempts,
        double delaySeconds
    );

    private static string Truncate(string text) =>
        text.Length <= MaxErrorLength ? text : text[..MaxErrorLength];
}
