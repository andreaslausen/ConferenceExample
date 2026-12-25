using MongoDB.Driver;

namespace ConferenceExample.EventStore;

/// <summary>
/// The outbox of the integration events, and at the same time their log: delivered entries are
/// never removed, so a context can have them delivered again, e.g. to rebuild a replica.
/// </summary>
public class MongoDbIntegrationEventLog(IMongoDatabase database)
    : MongoDbOutbox(database, IntegrationCollectionName, retention: null),
        IIntegrationEventPublisher
{
    public const string IntegrationCollectionName = "integration_events";

    public Task Publish(StoredEvent message, CancellationToken cancellationToken = default) =>
        AddIfAbsent(message, cancellationToken);
}
