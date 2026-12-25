using ConferenceExample.EventStore;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ConferenceExample.Conference.Persistence;

public class ConferenceEventStore(
    IMongoDatabase database,
    MongoDbOutbox outbox,
    MongoDbIntegrationEventLog integrationEvents,
    ILogger<ConferenceEventStore> logger
)
    : MongoDbEventStore(database, "conference_events", outbox, integrationEvents, logger),
        IConferenceEventStore { }
