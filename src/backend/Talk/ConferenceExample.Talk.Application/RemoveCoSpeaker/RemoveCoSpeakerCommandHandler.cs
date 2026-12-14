using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.RemoveCoSpeaker;

public class RemoveCoSpeakerCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IRemoveCoSpeakerCommandHandler
{
    public async Task<Result> Handle(RemoveCoSpeakerCommand command)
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

        var ownershipError = TalkOwnership.CheckOwner(
            talk,
            currentSpeakerId,
            "manage co-speakers of"
        );
        if (ownershipError is not null)
        {
            return ownershipError;
        }

        talk.RemoveCoSpeaker(new SpeakerId(new GuidV7(command.CoSpeakerId)));

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
