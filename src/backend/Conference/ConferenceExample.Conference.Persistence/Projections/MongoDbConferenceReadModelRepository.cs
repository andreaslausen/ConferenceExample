using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.Extensions;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.EventStore;
using MongoDB.Driver;

namespace ConferenceExample.Conference.Persistence.Projections;

public class MongoDbConferenceReadModelRepository
    : IConferenceDocumentRepository,
        IConferenceReadModelRepository
{
    private static readonly string[] PublicConferenceStatuses =
    [
        nameof(ConferenceStatus.CallForSpeakers),
        nameof(ConferenceStatus.CallForSpeakersClosed),
        nameof(ConferenceStatus.ProgramPublished),
    ];

    private readonly IMongoCollection<ConferenceDocument> _collection;

    public MongoDbConferenceReadModelRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<ConferenceDocument>("conference_readmodels");
    }

    public async Task<ConferenceDocument?> GetById(Guid conferenceId)
    {
        var filter = Builders<ConferenceDocument>.Filter.Eq(c => c.Id, conferenceId.ToString());
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task<IReadOnlyList<ConferenceDocument>> GetAll()
    {
        return await _collection.Find(FilterDefinition<ConferenceDocument>.Empty).ToListAsync();
    }

    async Task<Result<ConferenceDetailsReadModel>> IConferenceReadModelRepository.GetById(
        ConferenceId conferenceId
    )
    {
        var id = conferenceId.Value.Value;
        var filter = Builders<ConferenceDocument>.Filter.Eq(c => c.Id, id.ToString());
        var d = await _collection.Find(filter).FirstOrDefaultAsync();
        if (d is null)
        {
            return Error.NotFound($"Conference with id {id} not found.");
        }

        return new ConferenceDetailsReadModel(
            d.Id.ToGuid(),
            d.Name,
            d.Start,
            d.End,
            d.LocationName,
            d.Street,
            d.City,
            d.State,
            d.PostalCode,
            d.Country,
            new OrganizerId(new GuidV7(d.OrganizerId.ToGuid())),
            d.Status,
            d.TalkTypes.Select(tt => new ConferenceTalkTypeReadModel(
                    tt.Id.ToGuid(),
                    tt.Name,
                    tt.DurationInMinutes
                ))
                .ToList(),
            d.Rooms.Select(r => new ConferenceRoomReadModel(r.Id.ToGuid(), r.Name)).ToList(),
            d.TimeSlots.Select(s => new ConferenceTimeSlotReadModel(s.Id.ToGuid(), s.Start, s.End))
                .ToList(),
            d.Description,
            d.Website,
            d.SpeakerNotes,
            d.SubmissionDeadline
        );
    }

    async Task<(
        IReadOnlyList<ConferenceReadModel> Items,
        int TotalCount
    )> IConferenceReadModelRepository.GetAll(
        PageRequest pageRequest,
        ConferenceStatus? status,
        DateTimeOffset? openForSubmissionsAt
    )
    {
        var filter = Builders<ConferenceDocument>.Filter.In(
            c => c.Status,
            PublicConferenceStatuses
        );
        if (status is { } requested)
        {
            filter &= Builders<ConferenceDocument>.Filter.Eq(c => c.Status, requested.ToString());
        }

        if (openForSubmissionsAt is { } moment)
        {
            // A deadline is the last moment a talk can be submitted; a conference without one
            // accepts submissions for as long as its call is open.
            filter &=
                Builders<ConferenceDocument>.Filter.Eq(
                    c => c.Status,
                    nameof(ConferenceStatus.CallForSpeakers)
                )
                & Builders<ConferenceDocument>.Filter.Or(
                    Builders<ConferenceDocument>.Filter.Eq(c => c.SubmissionDeadline, null),
                    Builders<ConferenceDocument>.Filter.Gte(c => c.SubmissionDeadline, moment)
                );
        }

        var countTask = _collection.CountDocumentsAsync(filter);
        var documentsTask = _collection
            .Find(filter)
            .Skip(pageRequest.Skip)
            .Limit(pageRequest.PageSize)
            .ToListAsync();
        await Task.WhenAll(countTask, documentsTask);

        var items = documentsTask
            .Result.Select(d => new ConferenceReadModel(
                d.Id.ToGuid(),
                d.Name,
                d.Start,
                d.End,
                d.City,
                d.State,
                d.PostalCode,
                d.Country,
                d.Status
            ))
            .ToList();

        return (items, (int)countTask.Result);
    }

    async Task<(
        IReadOnlyList<ConferenceReadModel> Items,
        int TotalCount
    )> IConferenceReadModelRepository.GetByOrganizerId(
        OrganizerId organizerId,
        PageRequest pageRequest
    )
    {
        var filter = Builders<ConferenceDocument>.Filter.Eq(
            c => c.OrganizerId,
            organizerId.Value.Value.ToString()
        );

        var countTask = _collection.CountDocumentsAsync(filter);
        var documentsTask = _collection
            .Find(filter)
            .Skip(pageRequest.Skip)
            .Limit(pageRequest.PageSize)
            .ToListAsync();
        await Task.WhenAll(countTask, documentsTask);

        var items = documentsTask
            .Result.Select(d => new ConferenceReadModel(
                d.Id.ToGuid(),
                d.Name,
                d.Start,
                d.End,
                d.City,
                d.State,
                d.PostalCode,
                d.Country,
                d.Status
            ))
            .ToList();

        return (items, (int)countTask.Result);
    }

    public async Task Save(ConferenceDocument conferenceDocument)
    {
        await _collection.InsertOneIfAbsentAsync(conferenceDocument);
    }

    public async Task Update(ConferenceDocument conferenceDocument)
    {
        var filter = Builders<ConferenceDocument>.Filter.And(
            Builders<ConferenceDocument>.Filter.Eq(c => c.Id, conferenceDocument.Id),
            Builders<ConferenceDocument>.Filter.Lt(c => c.Version, conferenceDocument.Version)
        );

        _ = await _collection.ReplaceOneAsync(filter, conferenceDocument);
    }

    public async Task Delete(Guid conferenceId)
    {
        var filter = Builders<ConferenceDocument>.Filter.Eq(c => c.Id, conferenceId.ToString());
        await _collection.DeleteOneAsync(filter);
    }
}
