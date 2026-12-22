using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.Extensions;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.EventStore;
using MongoDB.Driver;

namespace ConferenceExample.Conference.Persistence.Projections;

public class MongoDbConferenceTalkReadModelRepository
    : IConferenceTalkDocumentRepository,
        IConferenceTalkReadModelRepository
{
    private readonly IMongoCollection<ConferenceTalkDocument> _collection;

    public MongoDbConferenceTalkReadModelRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<ConferenceTalkDocument>("conference_talk_readmodels");
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        var conferenceIndexKeys = Builders<ConferenceTalkDocument>.IndexKeys.Ascending(t =>
            t.ConferenceId
        );
        var conferenceIndexModel = new CreateIndexModel<ConferenceTalkDocument>(
            conferenceIndexKeys,
            new CreateIndexOptions { Name = "idx_conferenceId" }
        );

        _collection.Indexes.CreateOne(conferenceIndexModel);
    }

    public async Task<ConferenceTalkDocument?> Get(Guid conferenceId, Guid talkId)
    {
        var filter = Builders<ConferenceTalkDocument>.Filter.Eq(
            t => t.Id,
            ConferenceTalkDocument.BuildId(conferenceId, talkId)
        );
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<IReadOnlyList<ConferenceTalkDocument>> GetByConferenceId(Guid conferenceId)
    {
        var filter = Builders<ConferenceTalkDocument>.Filter.Eq(
            t => t.ConferenceId,
            conferenceId.ToString()
        );
        return await _collection.Find(filter).ToListAsync();
    }

    async Task<
        IReadOnlyList<ConferenceTalkReadModel>
    > IConferenceTalkReadModelRepository.GetByConferenceId(ConferenceId conferenceId)
    {
        var filter = Builders<ConferenceTalkDocument>.Filter.Eq(
            t => t.ConferenceId,
            conferenceId.Value.Value.ToString()
        );
        var documents = await _collection.Find(filter).ToListAsync();

        return documents.Select(ToReadModel).ToList();
    }

    async Task<(
        IReadOnlyList<ConferenceTalkReadModel> Items,
        int TotalCount
    )> IConferenceTalkReadModelRepository.GetByConferenceId(
        ConferenceId conferenceId,
        PageRequest pageRequest,
        ConferenceTalkFilter? talkFilter
    )
    {
        var builder = Builders<ConferenceTalkDocument>.Filter;
        var filter = builder.Eq(t => t.ConferenceId, conferenceId.Value.Value.ToString());

        if (talkFilter?.Status is { } status)
        {
            filter &= builder.Eq(t => t.Status, status.ToString());
        }

        if (talkFilter?.MinRating is { } minRating)
        {
            filter &= builder.Gte(t => t.Rating, minRating.Value);
        }

        // The best rated first; a talk without a rating sorts below every rating when descending.
        // The id keeps the pages stable.
        var sort =
            talkFilter?.SortByRating == true
                ? Builders<ConferenceTalkDocument>
                    .Sort.Descending(t => t.Rating)
                    .Ascending(t => t.Id)
                : Builders<ConferenceTalkDocument>.Sort.Ascending(t => t.Id);

        var countTask = _collection.CountDocumentsAsync(filter);
        var documentsTask = _collection
            .Find(filter)
            .Sort(sort)
            .Skip(pageRequest.Skip)
            .Limit(pageRequest.PageSize)
            .ToListAsync();
        await Task.WhenAll(countTask, documentsTask);

        var items = documentsTask.Result.Select(ToReadModel).ToList();

        return (items, (int)countTask.Result);
    }

    private static ConferenceTalkReadModel ToReadModel(ConferenceTalkDocument d) =>
        new(
            d.TalkId.ToGuid(),
            d.Title,
            d.Abstract,
            d.SpeakerId.ToGuid(),
            d.SpeakerFirstName,
            d.SpeakerLastName,
            d.SpeakerBiography,
            d.CoSpeakers.Select(c => new ConferenceTalkCoSpeaker(
                    c.SpeakerId.ToGuid(),
                    c.FirstName,
                    c.LastName,
                    c.Biography,
                    c.Company,
                    c.Links
                ))
                .ToList(),
            d.Status,
            d.Tags,
            d.TalkTypeId.ToGuid(),
            d.SlotStart,
            d.SlotEnd,
            d.RoomId != null ? (Guid?)d.RoomId.ToGuid() : null,
            d.RoomName,
            d.DecisionReason,
            d.Rating,
            d.ReviewComment,
            d.SpeakerCompany,
            d.SpeakerLinks,
            d.Language,
            d.Level,
            d.OrganizerNotes
        );

    public async Task Save(ConferenceTalkDocument talkDocument)
    {
        await _collection.InsertOneIfAbsentAsync(talkDocument);
    }

    public async Task Update(ConferenceTalkDocument talkDocument)
    {
        var filter = Builders<ConferenceTalkDocument>.Filter.And(
            Builders<ConferenceTalkDocument>.Filter.Eq(t => t.Id, talkDocument.Id),
            Builders<ConferenceTalkDocument>.Filter.Lt(t => t.Version, talkDocument.Version)
        );

        _ = await _collection.ReplaceOneAsync(filter, talkDocument);
    }

    public async Task Delete(Guid conferenceId, Guid talkId)
    {
        var filter = Builders<ConferenceTalkDocument>.Filter.Eq(
            t => t.Id,
            ConferenceTalkDocument.BuildId(conferenceId, talkId)
        );
        _ = await _collection.DeleteOneAsync(filter);
    }
}
