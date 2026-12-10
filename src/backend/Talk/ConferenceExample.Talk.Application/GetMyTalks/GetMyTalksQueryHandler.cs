using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.GetMyTalks;

public class GetMyTalksQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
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

        var items = talks
            .Select(talk => new GetMyTalksDto(
                talk.Id,
                talk.Title,
                talk.Abstract,
                talk.SpeakerId,
                talk.CoSpeakerIds.ToList(),
                new SpeakerId(new GuidV7(talk.SpeakerId)) == speakerId,
                talk.Tags.ToList(),
                talk.SubmissionCount
            ))
            .ToList();

        return (items, totalCount);
    }
}
