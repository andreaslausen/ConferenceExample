using Microsoft.Extensions.Logging;

namespace ConferenceExample.EventStore;

/// <summary>
/// Registry of the in-process handlers per event type. It holds no queue and no state about what
/// has been delivered: that is the job of the outbox (see <see cref="OutboxDispatcher"/>), which
/// makes delivery survive a crash and restart. Because the outbox delivers at least once, a
/// handler can see the same event more than once and must cope with that.
/// Handlers run in the process that hosts the dispatcher; several instances would need a shared
/// broker (RabbitMQ/Kafka) in place of this class.
/// </summary>
public partial class InMemoryEventBus : IEventBus
{
    private readonly ILogger _logger;
    private readonly Dictionary<string, List<Func<StoredEvent, Task>>> _subscriptions = [];
    private readonly Lock _subscriptionLock = new();

    public InMemoryEventBus(ILogger<InMemoryEventBus> logger)
        : this((ILogger)logger) { }

    protected InMemoryEventBus(ILogger logger) => _logger = logger;

    public void Subscribe(string eventType, Func<StoredEvent, Task> handler)
    {
        lock (_subscriptionLock)
        {
            if (!_subscriptions.TryGetValue(eventType, out var handlers))
            {
                handlers = [];
                _subscriptions[eventType] = handlers;
            }

            handlers.Add(handler);
        }
    }

    public async Task Dispatch(
        StoredEvent storedEvent,
        CancellationToken cancellationToken = default
    )
    {
        List<Func<StoredEvent, Task>> handlers;
        lock (_subscriptionLock)
        {
            if (!_subscriptions.TryGetValue(storedEvent.EventType, out var registered))
            {
                return;
            }

            handlers = [.. registered];
        }

        var failures = new List<Exception>();
        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await handler(storedEvent);
            }
            catch (Exception ex)
            {
                // Logged here, one line per handler, because the AggregateException below only
                // reaches the dispatcher as a single failure.
                LogHandlerFailed(
                    _logger,
                    DeliveryFailure.LevelOf(ex),
                    ex,
                    storedEvent.EventType,
                    storedEvent.Id
                );
                failures.Add(ex);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(
                $"{failures.Count} handler(s) failed for {storedEvent.EventType} {storedEvent.Id}.",
                failures
            );
        }
    }

    [LoggerMessage(Message = "A handler failed for {EventType} {StoredEventId}")]
    private static partial void LogHandlerFailed(
        ILogger logger,
        LogLevel level,
        Exception exception,
        string eventType,
        Guid storedEventId
    );
}
