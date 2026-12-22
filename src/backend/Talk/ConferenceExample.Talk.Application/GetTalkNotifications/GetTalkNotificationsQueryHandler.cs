using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;

namespace ConferenceExample.Talk.Application.GetTalkNotifications;

/// <summary>
/// Answers "is there news for me?" for the badge in the navigation: how many submissions of the
/// speaker's talks (as owner or co-speaker) were decided or rescheduled since the speaker last
/// looked at the talk, and how many invitations to co-speak a talk wait for an answer. A speaker
/// without a profile has no talks and no invitations: nothing is new to them.
/// </summary>
public class GetTalkNotificationsQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
    ITalkSubmissionReadModelRepository submissionReadModelRepository,
    ITalkSeenReadModelRepository seenReadModelRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IGetTalkNotificationsQueryHandler
{
    public async Task<Result<GetTalkNotificationsDto>> Handle(GetTalkNotificationsQuery query)
    {
        var speakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (speakerIdResult.IsFailure)
        {
            return speakerIdResult.Error.Code == ErrorCodes.SpeakerProfileRequired
                ? new GetTalkNotificationsDto(0, 0)
                : speakerIdResult.Error;
        }

        var speakerId = speakerIdResult.Value;

        var talkIds = await talkReadModelRepository.GetTalkIdsBySpeakerId(speakerId);

        var submissions = await submissionReadModelRepository.GetByTalkIds(talkIds);
        var seenAt = await seenReadModelRepository.GetSeenAt(speakerId, talkIds);

        var newCount = submissions.Count(submission =>
        {
            DateTimeOffset? seen = seenAt.TryGetValue(submission.TalkId, out var value)
                ? value
                : null;

            return TalkNotifications.IsNew(submission.DecisionChangedAt, seen)
                || TalkNotifications.IsNew(submission.ScheduleChangedAt, seen);
        });

        var invitations = await talkReadModelRepository.GetInvitedTo(speakerId);

        return new GetTalkNotificationsDto(newCount, invitations.Count);
    }
}
