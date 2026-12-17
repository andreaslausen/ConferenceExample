using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.DeclineCoSpeakerInvitation;

/// <summary>
/// The invited speaker turns the invitation down. Only they can answer their invitation: anyone
/// else — and a speaker whose invitation is gone, or whose talk has been deleted — gets 404, because
/// the talk is not theirs to know about.
/// </summary>
public class DeclineCoSpeakerInvitationCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IDeclineCoSpeakerInvitationCommandHandler
{
    public async Task<Result> Handle(DeclineCoSpeakerInvitationCommand command)
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));
        if (talkResult.IsFailure)
        {
            return talkResult.Error;
        }

        var talk = talkResult.Value;

        var currentSpeakerResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (currentSpeakerResult.IsFailure)
        {
            return currentSpeakerResult.Error;
        }

        var currentSpeakerId = currentSpeakerResult.Value;

        if (talk.IsDeleted || !talk.InvitedSpeakerIds.Contains(currentSpeakerId))
        {
            return Error.NotFound($"No invitation to talk {command.TalkId} found.");
        }

        talk.DeclineCoSpeakerInvitation(currentSpeakerId);

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
