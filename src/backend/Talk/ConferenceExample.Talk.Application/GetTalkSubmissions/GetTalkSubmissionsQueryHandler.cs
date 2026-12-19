using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.GetTalkSubmissions;

/// <summary>
/// Answers "where did I submit this talk, and what came of it?". Each entry shows the content as
/// it was submitted, plus the outcome the conference reported back.
/// </summary>
public class GetTalkSubmissionsQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
    ITalkSubmissionReadModelRepository submissionReadModelRepository,
    IConferenceReplica conferenceReplica,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IGetTalkSubmissionsQueryHandler
{
    public async Task<Result<IReadOnlyList<GetTalkSubmissionsDto>>> Handle(
        GetTalkSubmissionsQuery query
    )
    {
        var talkId = new TalkId(new GuidV7(query.TalkId));

        var talkResult = await talkReadModelRepository.GetById(talkId);
        if (talkResult.IsFailure)
        {
            return talkResult.Error;
        }

        var talk = talkResult.Value;

        var currentSpeakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (currentSpeakerIdResult.IsFailure)
        {
            return currentSpeakerIdResult.Error;
        }

        var currentSpeakerId = currentSpeakerIdResult.Value;

        if (new SpeakerId(new GuidV7(talk.SpeakerId)) != currentSpeakerId)
            return Error.NotFound($"Talk with id {query.TalkId} not found.");

        var submissions = await submissionReadModelRepository.GetByTalkId(talkId);

        var conferenceNames = await conferenceReplica.GetConferenceNames(
            submissions.Select(s => new ConferenceId(new GuidV7(s.ConferenceId))).ToList()
        );

        return submissions
            .Select(submission => new GetTalkSubmissionsDto(
                submission.ConferenceId,
                conferenceNames.TryGetValue(submission.ConferenceId, out var name)
                    ? name
                    : string.Empty,
                submission.TalkTypeId,
                submission.Status,
                submission.Reason,
                submission.ReasonCode,
                submission.SubmittedAt,
                submission.Title,
                submission.Abstract,
                submission.Tags.ToList(),
                submission.SlotStart,
                submission.SlotEnd,
                submission.RoomName,
                submission.DecisionReason
            ))
            .ToList();
    }
}
