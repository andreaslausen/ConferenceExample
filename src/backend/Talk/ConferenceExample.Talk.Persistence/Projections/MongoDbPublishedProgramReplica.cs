using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// Answers "is this talk part of a published program?" from two copies the Talk BC keeps anyway:
/// the submissions of the talk (accepted by which conference) and the conferences that have
/// published their program. Combining them at read time means it does not matter in which order
/// the Conference BC's decision and publication events arrive.
/// </summary>
public class MongoDbPublishedProgramReplica : IPublishedProgramReplica
{
    private readonly IMongoCollection<TalkSubmissionDocument> _submissions;
    private readonly IMongoCollection<ConferenceDocument> _conferences;

    public MongoDbPublishedProgramReplica(IMongoDatabase database)
    {
        _submissions = database.GetCollection<TalkSubmissionDocument>(
            TalkSubmissionDocument.CollectionName
        );
        _conferences = database.GetCollection<ConferenceDocument>(
            ConferenceDocument.CollectionName
        );
    }

    public async Task<bool> IsInPublishedProgram(TalkId talkId)
    {
        var id = talkId.Value.Value.ToString();
        var accepted = nameof(SubmissionStatus.Accepted);

        var acceptedBy = await _submissions
            .Find(s => s.TalkId == id && s.Status == accepted)
            .Project(s => s.ConferenceId)
            .ToListAsync();

        if (acceptedBy.Count == 0)
        {
            return false;
        }

        return await _conferences
            .Find(c => acceptedBy.Contains(c.Id) && c.ProgramPublished)
            .AnyAsync();
    }
}
