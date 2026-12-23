using ConferenceExample.EventStore;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ConferenceExample.Conference.Persistence;

public class ConferenceEventStore(
    IMongoDatabase database,
    MongoDbOutbox outbox,
    ILogger<ConferenceEventStore> logger
) : MongoDbEventStore(database, "conference_events", outbox, logger), IConferenceEventStore { }
