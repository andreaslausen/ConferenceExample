using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// Answers "what became of this submission?" from the submission documents, which the Conference
/// BC's answers are projected into. A withdrawn submission is only a marker and counts as none.
/// </summary>
public class MongoDbSubmissionOutcomeReplica : ISubmissionOutcomeReplica
{
    private readonly IMongoCollection<TalkSubmissionDocument> _submissions;

    public MongoDbSubmissionOutcomeReplica(IMongoDatabase database)
    {
        _submissions = database.GetCollection<TalkSubmissionDocument>(
            TalkSubmissionDocument.CollectionName
        );
    }

    public async Task<SubmissionStatus?> GetStatus(TalkId talkId, ConferenceId conferenceId)
    {
        var id = TalkSubmissionDocument.BuildId(talkId.Value.Value, conferenceId.Value.Value);

        // Documents written before withdrawing existed have no such field, hence "not true".
        var filter = Builders<TalkSubmissionDocument>.Filter.And(
            Builders<TalkSubmissionDocument>.Filter.Eq(s => s.Id, id),
            Builders<TalkSubmissionDocument>.Filter.Ne(s => s.Withdrawn, true)
        );

        var status = await _submissions.Find(filter).Project(s => s.Status).FirstOrDefaultAsync();

        return Enum.TryParse<SubmissionStatus>(status, out var parsed) ? parsed : null;
    }
}
