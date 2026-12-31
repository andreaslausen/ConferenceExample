using ConferenceExample.EventStore;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ConferenceExample.Speaker.Persistence;

public class SpeakerEventStore(
    IMongoDatabase database,
    MongoDbOutbox outbox,
    MongoDbIntegrationEventLog integrationEvents,
    ILogger<SpeakerEventStore> logger
)
    : MongoDbEventStore(database, "speaker_events", outbox, integrationEvents, logger),
        ISpeakerEventStore { }
