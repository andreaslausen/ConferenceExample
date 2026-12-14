using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.AddCoSpeaker;

public class AddCoSpeakerCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider,
    ISpeakerReplica speakerReplica
) : IAddCoSpeakerCommandHandler
{
    public async Task<Result> Handle(AddCoSpeakerCommand command)
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));
        if (talkResult.IsFailure)
        {
            return talkResult.Error;
        }

        var talk = talkResult.Value;

        // Only the owner manages co-speakers — a co-speaker cannot add further ones.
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

        // The Talk BC keeps no profile data, but its identity index tells it whether the profile
        // exists at all — a talk must not point at a speaker nobody can find.
        var coSpeakerId = new SpeakerId(new GuidV7(command.CoSpeakerId));

        if (!await speakerReplica.Exists(coSpeakerId))
        {
            return Error.NotFound(
                $"Speaker profile {command.CoSpeakerId} does not exist and cannot be added as co-speaker."
            );
        }

        talk.AddCoSpeaker(coSpeakerId);

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
