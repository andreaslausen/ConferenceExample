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
        _collection = database.GetCollection<ConferenceDocument>("talk_conference_replica");
    }

    public async Task Save(ConferenceDocument document)
    {
        // Replaces the copy only if it is older than this message, so one that is delivered again
        // (or late) does not undo a newer state.
        var filter = Builders<ConferenceDocument>.Filter.And(
            Builders<ConferenceDocument>.Filter.Eq(d => d.Id, document.Id),
            Builders<ConferenceDocument>.Filter.Lt(d => d.Version, document.Version)
        );
        var replaced = await _collection.ReplaceOneAsync(filter, document);

        // Nothing was replaced: either there is no copy yet and it is inserted, or the copy is
        // already as new or newer and the message is dropped.
        if (replaced.MatchedCount == 0)
        {
            await _collection.InsertOneIfAbsentAsync(document);
        }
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
        var closedByStatus = builder.In(d => d.Status, closed);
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
