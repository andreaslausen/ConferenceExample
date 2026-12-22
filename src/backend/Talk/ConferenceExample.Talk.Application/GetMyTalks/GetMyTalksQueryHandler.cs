using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.GetMyTalks;

/// <summary>
/// The signed-in speaker's talks. A speaker without a profile has no talks yet and
/// gets an empty page.
/// </summary>
public class GetMyTalksQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
    ITalkSubmissionReadModelRepository submissionReadModelRepository,
    ITalkSeenReadModelRepository seenReadModelRepository,
    IConferenceReplica conferenceReplica,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IGetMyTalksQueryHandler
{
    public async Task<Result<(IReadOnlyList<GetMyTalksDto> Items, int TotalCount)>> Handle(
        GetMyTalksQuery query
    )
    {
        var speakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (speakerIdResult.IsFailure)
        {
            return speakerIdResult.Error.Code == ErrorCodes.SpeakerProfileRequired
                ? (Array.Empty<GetMyTalksDto>(), 0)
                : speakerIdResult.Error;
        }

        var speakerId = speakerIdResult.Value;

        var (talks, totalCount) = await talkReadModelRepository.GetBySpeakerId(
            speakerId,
            query.PageRequest
        );

        var talkIds = talks.Select(talk => new TalkId(new GuidV7(talk.Id))).ToList();

        var submissions = (await submissionReadModelRepository.GetByTalkIds(talkIds)).ToLookup(
            submission => submission.TalkId
        );
        var seenAt = await seenReadModelRepository.GetSeenAt(speakerId, talkIds);

        var conferenceNames = await conferenceReplica.GetConferenceNames(
            submissions
                .SelectMany(group => group)
                .Select(submission => new ConferenceId(new GuidV7(submission.ConferenceId)))
                .Distinct()
                .ToList()
        );

        var items = talks
            .Select(talk => new GetMyTalksDto(
                talk.Id,
                talk.Title,
                talk.Abstract,
                talk.SpeakerId,
                talk.CoSpeakerIds.ToList(),
                new SpeakerId(new GuidV7(talk.SpeakerId)) == speakerId,
                talk.Tags.ToList(),
                talk.SubmissionCount,
                submissions[talk.Id]
                    .Select(submission => new GetMyTalksSubmissionDto(
                        submission.ConferenceId,
                        conferenceNames.TryGetValue(submission.ConferenceId, out var name)
                            ? name
                            : string.Empty,
                        submission.Status,
                        submission.SlotStart,
                        submission.SlotEnd,
                        submission.RoomName,
                        TalkNotifications.IsNew(
                            submission.DecisionChangedAt,
                            SeenAt(seenAt, talk.Id)
                        ),
                        TalkNotifications.IsNew(
                            submission.ScheduleChangedAt,
                            SeenAt(seenAt, talk.Id)
                        )
                    ))
                    .ToList()
            ))
            .ToList();

        return (items, totalCount);
    }

    private static DateTimeOffset? SeenAt(
        IReadOnlyDictionary<Guid, DateTimeOffset> seenAt,
        Guid talkId
    ) => seenAt.TryGetValue(talkId, out var value) ? value : null;
}
