using ConferenceExample.EventStore;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence;

public class TalkEventStore(
    IMongoDatabase database,
    MongoDbOutbox outbox,
    ILogger<TalkEventStore> logger
) : MongoDbEventStore(database, "talk_events", outbox, logger), ITalkEventStore { }
