using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.DeleteTalk;

public class DeleteTalkCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider,
    IPublishedProgramReplica publishedProgram
) : IDeleteTalkCommandHandler
{
    public async Task<Result> Handle(DeleteTalkCommand command)
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));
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

        var ownershipError = TalkOwnership.CheckOwner(talk, currentSpeakerId, "delete");
        if (ownershipError is not null)
        {
            return ownershipError;
        }

        // The published program still shows the talk, which would then outlive its speaker's talk.
        if (await publishedProgram.IsInPublishedProgram(talk.Id))
        {
            return TalkInPublishedProgram.Error("deleted");
        }

        talk.Delete();

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
