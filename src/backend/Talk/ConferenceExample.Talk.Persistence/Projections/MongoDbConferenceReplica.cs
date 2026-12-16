using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.Extensions;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

public class MongoDbConferenceReplica
    : IConferenceDocumentRepository,
        IConferenceReplica,
        ISubmissionWindowReplica
{
    private readonly IMongoCollection<ConferenceDocument> _collection;

    public MongoDbConferenceReplica(IMongoDatabase database)
    {
        _collection = database.GetCollection<ConferenceDocument>(ConferenceDocument.CollectionName);
    }

    public async Task Save(ConferenceDocument document)
    {
        // The creating event can be delivered again after renames. The copy that is there already
        // reflects a later version, and the renames themselves arrive as their own events
        // (UpdateName), so keeping it loses nothing.
        await _collection.InsertOneIfAbsentAsync(document);
    }

    public async Task UpdateName(Guid conferenceId, string name, long version)
    {
        // Only applies an event that is newer than what the copy reflects, so a renaming that
        // is delivered again (or late) does not undo a later one.
        var filter = Builders<ConferenceDocument>.Filter.And(
            Builders<ConferenceDocument>.Filter.Eq(d => d.Id, conferenceId.ToString()),
            Builders<ConferenceDocument>.Filter.Lt(d => d.Version, version)
        );
        var update = Builders<ConferenceDocument>
            .Update.Set(d => d.Name, name)
            .Set(d => d.Version, version);
        await _collection.UpdateOneAsync(filter, update);
    }

    public async Task UpdateDetails(
        Guid conferenceId,
        string name,
        DateTimeOffset? submissionDeadline,
        long version
    )
    {
        // Same guard as for the name: a repeated or late event changes nothing.
        var filter = Builders<ConferenceDocument>.Filter.And(
            Builders<ConferenceDocument>.Filter.Eq(d => d.Id, conferenceId.ToString()),
            Builders<ConferenceDocument>.Filter.Lt(d => d.Version, version)
        );
        var update = Builders<ConferenceDocument>
            .Update.Set(d => d.Name, name)
            .Set(d => d.SubmissionDeadline, submissionDeadline)
            .Set(d => d.Version, version);
        await _collection.UpdateOneAsync(filter, update);
    }

    public async Task UpdateStatus(
        Guid conferenceId,
        string status,
        bool programPublished,
        long version
    )
    {
        // Same guard as for the name: a repeated or late event changes nothing. Publishing cannot
        // be undone, so the flag is only ever set, never cleared.
        var filter = Builders<ConferenceDocument>.Filter.And(
            Builders<ConferenceDocument>.Filter.Eq(d => d.Id, conferenceId.ToString()),
            Builders<ConferenceDocument>.Filter.Lt(d => d.Version, version)
        );
        var update = Builders<ConferenceDocument>
            .Update.Set(d => d.Status, status)
            .Set(d => d.Version, version);
        if (programPublished)
        {
            update = update.Set(d => d.ProgramPublished, true);
        }

        await _collection.UpdateOneAsync(filter, update);
    }

    public async Task<bool> IsClosedForSubmissions(ConferenceId conferenceId, DateTimeOffset now)
    {
        var id = conferenceId.Value.Value.ToString();
        var closed = new[]
        {
            ConferenceStatusNames.CallForSpeakersClosed,
            ConferenceStatusNames.ProgramPublished,
        };

        var builder = Builders<ConferenceDocument>.Filter;
        var closedByStatus =
            builder.Eq(d => d.ProgramPublished, true) | builder.In(d => d.Status, closed);
        // The deadline is the last moment a talk can be submitted, so only a later "now" is too late.
        var pastDeadline = builder.Lt(d => d.SubmissionDeadline, now);

        return await _collection
            .Find(builder.Eq(d => d.Id, id) & (closedByStatus | pastDeadline))
            .AnyAsync();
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
