using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.GetTalkById;

/// <summary>
/// A talk is the speaker's own working material, so only its owner can read it here. Organizers
/// see what was submitted to their conference — a snapshot the Conference BC owns — through the
/// conference's own endpoints, never through this one.
/// </summary>
public class GetTalkByIdQueryHandler(
    ITalkReadModelRepository talkReadModelRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IGetTalkByIdQueryHandler
{
    public async Task<Result<GetTalkByIdDto>> Handle(GetTalkByIdQuery query)
    {
        var talk = await talkReadModelRepository.GetById(new TalkId(new GuidV7(query.TalkId)));

        if (talk is null)
            return Error.NotFound($"Talk with id {query.TalkId} not found.");

        var currentSpeakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (currentSpeakerIdResult.IsFailure)
        {
            return currentSpeakerIdResult.Error;
        }

        var currentSpeakerId = currentSpeakerIdResult.Value;

        // 404, not 403: talks aren't listed publicly, so revealing that a talk exists but
        // belongs to someone else would leak information an outsider shouldn't have.
        if (new SpeakerId(new GuidV7(talk.SpeakerId)) != currentSpeakerId)
            return Error.NotFound($"Talk with id {query.TalkId} not found.");

        return new GetTalkByIdDto(
            talk.Id,
            talk.Title,
            talk.Abstract,
            talk.SpeakerId,
            talk.Tags.ToList(),
            talk.SubmissionCount
        );
    }
}
