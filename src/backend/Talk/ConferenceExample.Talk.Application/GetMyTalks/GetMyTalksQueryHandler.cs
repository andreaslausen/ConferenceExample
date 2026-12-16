using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.GetMyTalks;

public class GetMyTalksQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
    ITalkSubmissionReadModelRepository submissionReadModelRepository,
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
            return speakerIdResult.Error;
        }

        var speakerId = speakerIdResult.Value;

        var (talks, totalCount) = await talkReadModelRepository.GetBySpeakerId(
            speakerId,
            query.PageRequest
        );

        var ownedTalkIds = talks
            .Where(talk => new SpeakerId(new GuidV7(talk.SpeakerId)) == speakerId)
            .Select(talk => new TalkId(new GuidV7(talk.Id)))
            .ToList();

        var submissions = (await submissionReadModelRepository.GetByTalkIds(ownedTalkIds)).ToLookup(
            submission => submission.TalkId
        );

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
                        submission.RoomName
                    ))
                    .ToList()
            ))
            .ToList();

        return (items, totalCount);
    }
}
