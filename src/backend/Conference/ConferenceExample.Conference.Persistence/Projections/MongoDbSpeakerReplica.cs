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
        // Only replaces a copy that is older than this event; the upsert then has nothing to
        // match and its insert collides with the newer copy, which is the "ignore" case.
        var filter = Builders<SpeakerDocument>.Filter.And(
            Builders<SpeakerDocument>.Filter.Eq(s => s.Id, document.Id),
            Builders<SpeakerDocument>.Filter.Or(
                Builders<SpeakerDocument>.Filter.Exists(s => s.Version, false),
                Builders<SpeakerDocument>.Filter.Lt(s => s.Version, document.Version)
            )
        );

        try
        {
            await _collection.ReplaceOneAsync(
                filter,
                document,
                new ReplaceOptions { IsUpsert = true }
            );
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey) { }
    }
}
