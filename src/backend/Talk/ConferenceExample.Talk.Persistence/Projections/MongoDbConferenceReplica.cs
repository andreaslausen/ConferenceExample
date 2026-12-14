using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.Extensions;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

public class MongoDbConferenceReplica : IConferenceDocumentRepository, IConferenceReplica
{
    private readonly IMongoCollection<ConferenceDocument> _collection;

    public MongoDbConferenceReplica(IMongoDatabase database)
    {
        _collection = database.GetCollection<ConferenceDocument>("talk_conference_replica");
    }

    public async Task Save(ConferenceDocument document)
    {
        // The creating event can be delivered again after renames: keep the copy that is there.
        await _collection.InsertOneIfAbsentAsync(document);
    }

    public async Task UpdateName(Guid conferenceId, string name, long version)
    {
        // Only applies an event that is newer than what the copy reflects, so a renaming that
        // is delivered again (or late) does not undo a later one.
        var filter = Builders<ConferenceDocument>.Filter.And(
            Builders<ConferenceDocument>.Filter.Eq(d => d.Id, conferenceId.ToString()),
            Builders<ConferenceDocument>.Filter.Or(
                Builders<ConferenceDocument>.Filter.Exists(d => d.Version, false),
                Builders<ConferenceDocument>.Filter.Lt(d => d.Version, version)
            )
        );
        var update = Builders<ConferenceDocument>
            .Update.Set(d => d.Name, name)
            .Set(d => d.Version, version);
        await _collection.UpdateOneAsync(filter, update);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetConferenceNames(
        IReadOnlyCollection<ConferenceId> conferenceIds
    )
    {
        if (conferenceIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var ids = conferenceIds.Select(id => id.Value.Value.ToString()).ToList();
        var filter = Builders<ConferenceDocument>.Filter.In(d => d.Id, ids);

        var documents = await _collection.Find(filter).ToListAsync();

        return documents.ToDictionary(d => d.Id.ToGuid(), d => d.Name);
    }
}
