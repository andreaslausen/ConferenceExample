using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.InviteCoSpeaker;

public class InviteCoSpeakerCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider,
    ISpeakerReplica speakerReplica
) : IInviteCoSpeakerCommandHandler
{
    public async Task<Result> Handle(InviteCoSpeakerCommand command)
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));
        if (talkResult.IsFailure)
        {
            return talkResult.Error;
        }

        var talk = talkResult.Value;

        // Only the owner manages co-speakers — a co-speaker cannot invite further ones.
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
                $"Speaker profile {command.CoSpeakerId} does not exist and cannot be invited as co-speaker.",
                ErrorCodes.CoSpeakerProfileNotFound
            );
        }

        // The speaker is only invited; they become a co-speaker when they accept.
        talk.InviteCoSpeaker(coSpeakerId);

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
