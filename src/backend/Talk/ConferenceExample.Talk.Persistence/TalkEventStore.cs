using ConferenceExample.EventStore;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence;

public class TalkEventStore(IMongoDatabase database, MongoDbOutbox outbox)
    : MongoDbEventStore(database, "talk_events", outbox),
        ITalkEventStore { }
