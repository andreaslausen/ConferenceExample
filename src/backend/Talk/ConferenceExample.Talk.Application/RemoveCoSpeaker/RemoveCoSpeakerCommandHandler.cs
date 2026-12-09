using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.RemoveCoSpeaker;

public class RemoveCoSpeakerCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : IRemoveCoSpeakerCommandHandler
{
    public async Task Handle(RemoveCoSpeakerCommand command)
    {
        var talk = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));

        var currentSpeakerId = await currentSpeakerProvider.GetCurrentSpeakerId();

        if (talk.SpeakerId != currentSpeakerId)
        {
            throw new UnauthorizedAccessException(
                $"Speaker {currentSpeakerId.Value} is not authorized to manage co-speakers of talk {talk.Id.Value}."
            );
        }

        talk.RemoveCoSpeaker(new SpeakerId(new GuidV7(command.CoSpeakerId)));

        await talkRepository.Save(talk);
    }
}
