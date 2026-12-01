using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.DeleteTalk;

public class DeleteTalkCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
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

        if (talk.SpeakerId != currentSpeakerId)
        {
            return Error.Forbidden(
                $"Speaker {currentSpeakerId.Value} is not authorized to delete talk {talk.Id.Value}."
            );
        }

        talk.Delete();

        await talkRepository.Save(talk);

        return Result.Success();
    }
}
