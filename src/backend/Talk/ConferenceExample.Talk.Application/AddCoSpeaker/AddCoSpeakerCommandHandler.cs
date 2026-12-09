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
    public async Task Handle(AddCoSpeakerCommand command)
    {
        var talk = await talkRepository.GetById(new TalkId(new GuidV7(command.TalkId)));

        // Only the owner manages co-speakers — a co-speaker cannot add further ones.
        var currentSpeakerId = await currentSpeakerProvider.GetCurrentSpeakerId();

        if (talk.SpeakerId != currentSpeakerId)
        {
            throw new UnauthorizedAccessException(
                $"Speaker {currentSpeakerId.Value} is not authorized to manage co-speakers of talk {talk.Id.Value}."
            );
        }

        // The Talk BC keeps no profile data, but its identity index tells it whether the profile
        // exists at all — a talk must not point at a speaker nobody can find.
        var coSpeakerId = new SpeakerId(new GuidV7(command.CoSpeakerId));

        if (!await speakerReplica.Exists(coSpeakerId))
        {
            throw new NotFoundException(
                $"Speaker profile {command.CoSpeakerId} does not exist and cannot be added as co-speaker."
            );
        }

        talk.AddCoSpeaker(coSpeakerId);

        await talkRepository.Save(talk);
    }
}
