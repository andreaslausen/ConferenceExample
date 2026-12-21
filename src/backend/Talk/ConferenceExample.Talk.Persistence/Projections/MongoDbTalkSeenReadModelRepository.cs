using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.Extensions;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

public class MongoDbTalkSeenReadModelRepository
    : ITalkSeenDocumentRepository,
        ITalkSeenReadModelRepository
{
    private readonly IMongoCollection<TalkSeenDocument> _collection;

    public MongoDbTalkSeenReadModelRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<TalkSeenDocument>(TalkSeenDocument.CollectionName);

        _collection.Indexes.CreateOne(
            new CreateIndexModel<TalkSeenDocument>(
                Builders<TalkSeenDocument>.IndexKeys.Ascending(s => s.SpeakerId),
                new CreateIndexOptions { Name = "idx_speakerId" }
            )
        );
    }

    public Task Save(TalkSeenDocument document) => _collection.InsertOneIfAbsentAsync(document);

    public Task Update(TalkSeenDocument document) =>
        _collection.ReplaceOneAsync(
            Builders<TalkSeenDocument>.Filter.And(
                Builders<TalkSeenDocument>.Filter.Eq(s => s.Id, document.Id),
                Builders<TalkSeenDocument>.Filter.Lt(s => s.Version, document.Version)
            ),
            document
        );

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetSeenAt(
        SpeakerId speakerId,
        IReadOnlyCollection<TalkId> talkIds
    )
    {
        if (talkIds.Count == 0)
        {
            return new Dictionary<Guid, DateTimeOffset>();
        }

        var filter = Builders<TalkSeenDocument>.Filter.And(
            Builders<TalkSeenDocument>.Filter.Eq(
                s => s.SpeakerId,
                speakerId.Value.Value.ToString()
            ),
            Builders<TalkSeenDocument>.Filter.In(
                s => s.TalkId,
                talkIds.Select(id => id.Value.Value.ToString())
            )
        );

        var documents = await _collection.Find(filter).ToListAsync();

        return documents.ToDictionary(d => d.TalkId.ToGuid(), d => d.SeenAt);
    }
}
