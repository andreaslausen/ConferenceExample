using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ConferenceExample.EventStore;

public abstract partial class MongoDbEventStore : IEventStore
{
    private readonly IMongoCollection<StoredEvent> _eventsCollection;
    private readonly MongoDbOutbox _outbox;
    private readonly MongoDbIntegrationEventLog _integrationEvents;
    private readonly ILogger _logger;
    private readonly string _collectionName;

    protected MongoDbEventStore(
        IMongoDatabase database,
        string collectionName,
        MongoDbOutbox outbox,
        MongoDbIntegrationEventLog integrationEvents,
        ILogger logger
    )
    {
        _eventsCollection = database.GetCollection<StoredEvent>(collectionName);
        _outbox = outbox;
        _integrationEvents = integrationEvents;
        _logger = logger;
        _collectionName = collectionName;
        CreateIndexes();
    }

    private const string AggregateVersionIndexName = "idx_aggregate_version";

    private void CreateIndexes()
    {
        var aggregateIndexKeys = Builders<StoredEvent>
            .IndexKeys.Ascending(e => e.AggregateId)
            .Ascending(e => e.Version);

        var aggregateIndexModel = new CreateIndexModel<StoredEvent>(
            aggregateIndexKeys,
            new CreateIndexOptions { Name = AggregateVersionIndexName, Unique = true }
        );

        var versionIndexKeys = Builders<StoredEvent>.IndexKeys.Ascending(e => e.Version);
        var versionIndexModel = new CreateIndexModel<StoredEvent>(
            versionIndexKeys,
            new CreateIndexOptions { Name = "idx_version" }
        );

        _eventsCollection.Indexes.CreateMany(new[] { aggregateIndexModel, versionIndexModel });
    }

    public async Task AppendEvents(
        Guid aggregateId,
        IEnumerable<StoredEvent> events,
        long expectedVersion,
        IReadOnlyList<StoredEvent>? integrationEvents = null
    )
    {
        var eventsList = events.ToList();
        if (eventsList.Count == 0)
        {
            return;
        }

        // Indexes cannot be created inside the transaction below.
        await _outbox.EnsureReady();
        await _integrationEvents.EnsureReady();

        using var session = await _eventsCollection.Database.Client.StartSessionAsync();

        try
        {
            await session.WithTransactionAsync(
                async (sessionHandle, cancellationToken) =>
                {
                    var currentVersion = await GetCurrentVersion(aggregateId, sessionHandle);

                    if (currentVersion != expectedVersion)
                    {
                        LogVersionConflict(
                            _logger,
                            _collectionName,
                            aggregateId,
                            expectedVersion,
                            currentVersion
                        );
                        throw new ConcurrencyException(
                            $"Expected version {expectedVersion} but found {currentVersion} for aggregate {aggregateId}."
                        );
                    }

                    await _eventsCollection.InsertManyAsync(
                        sessionHandle,
                        eventsList,
                        cancellationToken: cancellationToken
                    );

                    // Same transaction as the events: an event that is committed is also queued
                    // for delivery, and neither can exist without the other.
                    await _outbox.Add(sessionHandle, eventsList, cancellationToken);

                    if (integrationEvents is { Count: > 0 })
                    {
                        await _integrationEvents.Add(
                            sessionHandle,
                            integrationEvents,
                            cancellationToken
                        );
                    }

                    return Task.CompletedTask;
                }
            );
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            LogDuplicateEvent(_logger, _collectionName, aggregateId);
            throw DuplicateEvent(aggregateId, ex);
        }
        // InsertMany reports duplicate keys as a bulk write failure, not as a MongoWriteException.
        catch (MongoBulkWriteException ex)
            when (ex.WriteErrors.Any(e => e.Category == ServerErrorCategory.DuplicateKey))
        {
            LogDuplicateEvent(_logger, _collectionName, aggregateId);
            throw DuplicateEvent(aggregateId, ex);
        }

        LogAppended(
            _logger,
            eventsList.Count,
            _collectionName,
            aggregateId,
            eventsList[^1].Version,
            string.Join(", ", eventsList.Select(e => e.EventType))
        );

        // Delivery is the dispatchers' job and does not depend on this call: if the process dies
        // right here, the outbox entries are still there. The signal just saves it a poll.
        _outbox.Signal();
        if (integrationEvents is { Count: > 0 })
        {
            _integrationEvents.Signal();
        }
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Stored {Count} event(s) in {Collection} for aggregate {AggregateId}, now at version {Version}: {EventTypes}"
    )]
    private static partial void LogAppended(
        ILogger logger,
        int count,
        string collection,
        Guid aggregateId,
        long version,
        string eventTypes
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Concurrency conflict in {Collection} for aggregate {AggregateId}: expected version {ExpectedVersion}, found {CurrentVersion}"
    )]
    private static partial void LogVersionConflict(
        ILogger logger,
        string collection,
        Guid aggregateId,
        long expectedVersion,
        long currentVersion
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Concurrency conflict in {Collection} for aggregate {AggregateId}: another writer stored the same version first"
    )]
    private static partial void LogDuplicateEvent(
        ILogger logger,
        string collection,
        Guid aggregateId
    );

    private static ConcurrencyException DuplicateEvent(Guid aggregateId, Exception inner) =>
        new(
            $"Duplicate event detected for aggregate {aggregateId}. Possible concurrency conflict.",
            inner
        );

    public async Task<IReadOnlyList<StoredEvent>> GetEvents(Guid aggregateId)
    {
        var filter = Builders<StoredEvent>.Filter.Eq(e => e.AggregateId, aggregateId);
        var sort = Builders<StoredEvent>.Sort.Ascending(e => e.Version);

        var events = await _eventsCollection.Find(filter).Sort(sort).ToListAsync();

        return events;
    }

    private async Task<long> GetCurrentVersion(
        Guid aggregateId,
        IClientSessionHandle? session = null
    )
    {
        var filter = Builders<StoredEvent>.Filter.Eq(e => e.AggregateId, aggregateId);
        var sort = Builders<StoredEvent>.Sort.Descending(e => e.Version);

        var latestEvent =
            session != null
                ? await _eventsCollection
                    .Find(session, filter)
                    .Sort(sort)
                    .Limit(1)
                    .FirstOrDefaultAsync()
                : await _eventsCollection.Find(filter).Sort(sort).Limit(1).FirstOrDefaultAsync();

        return latestEvent?.Version ?? -1;
    }
}
