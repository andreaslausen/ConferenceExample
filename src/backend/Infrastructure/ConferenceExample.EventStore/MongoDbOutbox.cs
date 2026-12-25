using System.Threading.Channels;
using MongoDB.Driver;

namespace ConferenceExample.EventStore;

/// <summary>
/// The outbox of the domain events, shared by all event stores. Entries are written by the stores
/// inside the append transaction (<see cref="Add"/>), and read, in order, by the
/// <see cref="OutboxDispatcher"/>. The integration events have their own
/// (<see cref="MongoDbIntegrationEventLog"/>).
/// </summary>
public class MongoDbOutbox
{
    public const string CollectionName = "event_outbox";

    private static readonly TimeSpan DispatchedRetention = TimeSpan.FromDays(7);

    private readonly IMongoCollection<OutboxEntry> _collection;
    private readonly TimeSpan? _retention;

    // Capacity one and DropWrite: a signal only means "look again", so several in a row are one.
    private readonly Channel<bool> _signal = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite }
    );

    private readonly SemaphoreSlim _readyGate = new(1, 1);
    private bool _ready;

    public MongoDbOutbox(IMongoDatabase database)
        : this(database, CollectionName, DispatchedRetention) { }

    /// <param name="retention">
    /// How long delivered entries are kept; <c>null</c> keeps them for good.
    /// </param>
    protected MongoDbOutbox(IMongoDatabase database, string collectionName, TimeSpan? retention)
    {
        // No database access here: the dispatcher is created when the host starts, which must
        // not need a reachable MongoDB (e.g. when the OpenAPI document is generated at build time).
        _collection = database.GetCollection<OutboxEntry>(collectionName);
        _retention = retention;
    }

    /// <summary>
    /// Creates the indexes (and with them the collection) on first use. Callers that write inside
    /// a transaction call this beforehand, as indexes cannot be created within one.
    /// </summary>
    internal async Task EnsureReady(CancellationToken cancellationToken = default)
    {
        if (_ready)
        {
            return;
        }

        await _readyGate.WaitAsync(cancellationToken);
        try
        {
            if (_ready)
            {
                return;
            }

            // Serves the dispatcher: pending entries in delivery order.
            var pendingIndex = new CreateIndexModel<OutboxEntry>(
                Builders<OutboxEntry>
                    .IndexKeys.Ascending(e => e.DispatchedAt)
                    .Ascending(e => e.CreatedAt),
                new CreateIndexOptions { Name = "idx_pending" }
            );

            await _collection.Indexes.CreateOneAsync(
                pendingIndex,
                cancellationToken: cancellationToken
            );

            // Delivered entries with a retention are only kept for a while for diagnosis. Entries
            // that are still pending have no DispatchedAt and are never expired.
            if (_retention is { } retention)
            {
                var retentionIndex = new CreateIndexModel<OutboxEntry>(
                    Builders<OutboxEntry>.IndexKeys.Ascending(e => e.DispatchedAt),
                    new CreateIndexOptions { Name = "idx_dispatched_ttl", ExpireAfter = retention }
                );

                await _collection.Indexes.CreateOneAsync(
                    retentionIndex,
                    cancellationToken: cancellationToken
                );
            }

            _ready = true;
        }
        finally
        {
            _readyGate.Release();
        }
    }

    /// <summary>
    /// Writes an entry per event as part of the caller's transaction, so the events and their
    /// outbox entries are committed — or not — together.
    /// </summary>
    internal Task Add(
        IClientSessionHandle session,
        IEnumerable<StoredEvent> events,
        CancellationToken cancellationToken
    )
    {
        var createdAt = DateTimeOffset.UtcNow;
        var entries = events.Select(e => OutboxEntry.From(e, createdAt)).ToList();
        return _collection.InsertManyAsync(session, entries, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Writes a single entry outside of any transaction. An entry whose id is there already is left
    /// as it is.
    /// </summary>
    protected async Task AddIfAbsent(StoredEvent storedEvent, CancellationToken cancellationToken)
    {
        await EnsureReady(cancellationToken);

        try
        {
            await _collection.InsertOneAsync(
                OutboxEntry.From(storedEvent, DateTimeOffset.UtcNow),
                cancellationToken: cancellationToken
            );
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            // Already queued or delivered under this id.
            return;
        }

        Signal();
    }

    /// <summary>Tells the dispatcher that new entries were committed, so it need not wait to poll.</summary>
    public void Signal() => _signal.Writer.TryWrite(true);

    /// <summary>Waits until <see cref="Signal"/> is called or the timeout passes, whichever is first.</summary>
    internal async Task WaitForSignal(TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        timeoutSource.CancelAfter(timeout);

        try
        {
            await _signal.Reader.ReadAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timed out: poll anyway, to pick up retries and entries written by another instance.
        }
    }

    /// <summary>
    /// The oldest undelivered entries that are due, in the order they were written. An aggregate
    /// with an entry that still waits for its retry is left out as a whole: its later entries must
    /// not overtake that one, and they must not fill up the batch and hide what other aggregates
    /// have to deliver.
    /// </summary>
    internal async Task<IReadOnlyList<OutboxEntry>> GetDue(
        int limit,
        CancellationToken cancellationToken
    )
    {
        await EnsureReady(cancellationToken);

        var pending = Builders<OutboxEntry>.Filter.Eq(e => e.DispatchedAt, null);
        var waiting = await (
            await _collection.DistinctAsync(
                e => e.AggregateId,
                pending
                    & Builders<OutboxEntry>.Filter.Gt(e => e.NextAttemptAt, DateTimeOffset.UtcNow),
                cancellationToken: cancellationToken
            )
        ).ToListAsync(cancellationToken);

        return await _collection
            .Find(pending & Builders<OutboxEntry>.Filter.Nin(e => e.AggregateId, waiting))
            .SortBy(e => e.CreatedAt)
            .ThenBy(e => e.Version)
            .Limit(limit)
            .ToListAsync(cancellationToken);
    }

    internal Task MarkDispatched(Guid id, CancellationToken cancellationToken) =>
        _collection.UpdateOneAsync(
            Builders<OutboxEntry>.Filter.Eq(e => e.Id, id),
            Builders<OutboxEntry>
                .Update.Set(e => e.DispatchedAt, DateTimeOffset.UtcNow)
                .Set(e => e.LastError, null),
            cancellationToken: cancellationToken
        );

    internal Task MarkFailed(
        Guid id,
        int attempts,
        DateTimeOffset nextAttemptAt,
        string error,
        CancellationToken cancellationToken
    ) =>
        _collection.UpdateOneAsync(
            Builders<OutboxEntry>.Filter.Eq(e => e.Id, id),
            Builders<OutboxEntry>
                .Update.Set(e => e.Attempts, attempts)
                .Set(e => e.NextAttemptAt, nextAttemptAt)
                .Set(e => e.LastError, error),
            cancellationToken: cancellationToken
        );
}
