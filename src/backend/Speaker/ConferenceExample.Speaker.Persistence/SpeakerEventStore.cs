using ConferenceExample.EventStore;
using MongoDB.Driver;

namespace ConferenceExample.Speaker.Persistence;

public class SpeakerEventStore(IMongoDatabase database, MongoDbOutbox outbox)
    : MongoDbEventStore(database, "speaker_events", outbox),
        ISpeakerEventStore { }
