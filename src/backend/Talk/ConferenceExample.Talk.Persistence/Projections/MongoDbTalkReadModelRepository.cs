using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.Extensions;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

public class MongoDbTalkReadModelRepository : ITalkDocumentRepository, ITalkReadModelRepository
{
    private readonly IMongoCollection<TalkDocument> _collection;

    public MongoDbTalkReadModelRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<TalkDocument>("talk_readmodels");
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        var speakerIndexKeys = Builders<TalkDocument>.IndexKeys.Ascending(t => t.SpeakerId);
        var speakerIndexModel = new CreateIndexModel<TalkDocument>(
            speakerIndexKeys,
            new CreateIndexOptions { Name = "idx_speakerId" }
        );

        var coSpeakerIndexKeys = Builders<TalkDocument>.IndexKeys.Ascending(t => t.CoSpeakerIds);
        var coSpeakerIndexModel = new CreateIndexModel<TalkDocument>(
            coSpeakerIndexKeys,
            new CreateIndexOptions { Name = "idx_coSpeakerIds" }
        );

        var invitedIndexKeys = Builders<TalkDocument>.IndexKeys.Ascending(t => t.InvitedSpeakerIds);
        var invitedIndexModel = new CreateIndexModel<TalkDocument>(
            invitedIndexKeys,
            new CreateIndexOptions { Name = "idx_invitedSpeakerIds" }
        );

        _collection.Indexes.CreateMany([speakerIndexModel, coSpeakerIndexModel, invitedIndexModel]);
    }

    public async Task<TalkDocument?> GetById(Guid talkId)
    {
        var filter = Builders<TalkDocument>.Filter.Eq(t => t.Id, talkId.ToString());
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    async Task<Result<TalkReadModel>> ITalkReadModelRepository.GetById(TalkId talkId)
    {
        var id = talkId.Value.Value;
        var filter = Builders<TalkDocument>.Filter.Eq(t => t.Id, id.ToString());
        var document = await _collection.Find(filter).FirstOrDefaultAsync();

        if (document is null)
        {
            return Error.NotFound($"Talk with id {id} not found.");
        }

        return ToReadModel(document);
    }

    async Task<(
        IReadOnlyList<TalkReadModel> Items,
        int TotalCount
    )> ITalkReadModelRepository.GetBySpeakerId(SpeakerId speakerId, PageRequest pageRequest)
    {
        // "My talks" are the ones the speaker owns plus the ones they co-speak.
        var id = speakerId.Value.Value.ToString();
        var filter = Builders<TalkDocument>.Filter.Or(
            Builders<TalkDocument>.Filter.Eq(t => t.SpeakerId, id),
            Builders<TalkDocument>.Filter.AnyEq(t => t.CoSpeakerIds, id)
        );

        var countTask = _collection.CountDocumentsAsync(filter);
        var documentsTask = _collection
            .Find(filter)
            .Skip(pageRequest.Skip)
            .Limit(pageRequest.PageSize)
            .ToListAsync();
        await Task.WhenAll(countTask, documentsTask);

        var items = documentsTask.Result.Select(ToReadModel).ToList();

        return (items, (int)countTask.Result);
    }

    async Task<IReadOnlyList<TalkReadModel>> ITalkReadModelRepository.GetInvitedTo(
        SpeakerId speakerId
    )
    {
        var filter = Builders<TalkDocument>.Filter.AnyEq(
            t => t.InvitedSpeakerIds,
            speakerId.Value.Value.ToString()
        );

        var documents = await _collection.Find(filter).SortBy(t => t.Title).ToListAsync();

        return documents.Select(ToReadModel).ToList();
    }

    async Task<IReadOnlyList<TalkId>> ITalkReadModelRepository.GetTalkIdsBySpeakerId(
        SpeakerId speakerId
    )
    {
        var id = speakerId.Value.Value.ToString();
        var filter = Builders<TalkDocument>.Filter.Or(
            Builders<TalkDocument>.Filter.Eq(t => t.SpeakerId, id),
            Builders<TalkDocument>.Filter.AnyEq(t => t.CoSpeakerIds, id)
        );

        var ids = await _collection.Find(filter).Project(t => t.Id).ToListAsync();

        return ids.Select(talkId => new TalkId(new GuidV7(talkId.ToGuid()))).ToList();
    }

    private static TalkReadModel ToReadModel(TalkDocument document) =>
        new(
            document.Id.ToGuid(),
            document.Title,
            document.Abstract,
            document.SpeakerId.ToGuid(),
            document.CoSpeakerIds.Select(id => id.ToGuid()).ToList(),
            document.Tags,
            document.SubmissionCount,
            document.InvitedSpeakerIds.Select(id => id.ToGuid()).ToList(),
            document.Language,
            document.Level,
            document.OrganizerNotes
        );

    public async Task Save(TalkDocument talkDocument)
    {
        await _collection.InsertOneIfAbsentAsync(talkDocument);
    }

    public async Task Update(TalkDocument talkDocument)
    {
        var filter = Builders<TalkDocument>.Filter.And(
            Builders<TalkDocument>.Filter.Eq(t => t.Id, talkDocument.Id),
            Builders<TalkDocument>.Filter.Lt(t => t.Version, talkDocument.Version)
        );

        _ = await _collection.ReplaceOneAsync(filter, talkDocument);
    }

    public async Task Delete(Guid talkId)
    {
        var filter = Builders<TalkDocument>.Filter.Eq(t => t.Id, talkId.ToString());
        await _collection.DeleteOneAsync(filter);
    }
}
