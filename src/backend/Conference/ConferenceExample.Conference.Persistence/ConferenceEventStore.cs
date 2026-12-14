using ConferenceExample.EventStore;
using MongoDB.Driver;

namespace ConferenceExample.Conference.Persistence;

public class ConferenceEventStore(IMongoDatabase database, MongoDbOutbox outbox)
    : MongoDbEventStore(database, "conference_events", outbox),
        IConferenceEventStore { }
