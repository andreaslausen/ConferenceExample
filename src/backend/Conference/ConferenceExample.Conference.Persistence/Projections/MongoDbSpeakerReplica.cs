using ConferenceExample.EventStore;
using MongoDB.Driver;

namespace ConferenceExample.Conference.Persistence.Projections;

public class MongoDbSpeakerReplica : ISpeakerDocumentRepository
{
    private readonly IMongoCollection<SpeakerDocument> _collection;

    public MongoDbSpeakerReplica(IMongoDatabase database)
    {
        _collection = database.GetCollection<SpeakerDocument>("conference_speaker_replica");
    }

    public async Task<SpeakerDocument?> GetById(Guid speakerId)
    {
        var filter = Builders<SpeakerDocument>.Filter.Eq(s => s.Id, speakerId.ToString());
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task Save(SpeakerDocument document)
    {
        // Replaces the copy only if it is older than this event, so an event that is delivered
        // again (or late) does not undo a newer profile.
        var filter = Builders<SpeakerDocument>.Filter.And(
            Builders<SpeakerDocument>.Filter.Eq(s => s.Id, document.Id),
            Builders<SpeakerDocument>.Filter.Lt(s => s.Version, document.Version)
        );
        var replaced = await _collection.ReplaceOneAsync(filter, document);

        // Nothing was replaced: either there is no copy yet — then this is the first event and it
        // is inserted — or the copy is already as new or newer, and the event is dropped.
        if (replaced.MatchedCount == 0)
        {
            await _collection.InsertOneIfAbsentAsync(document);
        }
    }
}
