using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application.CreateTalk;

public class CreateTalkCommandHandler(
    ITalkRepository talkRepository,
    ICurrentSpeakerProvider currentSpeakerProvider
) : ICreateTalkCommandHandler
{
    public async Task<Result<Guid>> Handle(CreateTalkCommand command)
    {
        var speakerIdResult = await currentSpeakerProvider.GetCurrentSpeakerId();
        if (speakerIdResult.IsFailure)
        {
            return speakerIdResult.Error;
        }

        var speakerId = speakerIdResult.Value;

        var talkId = new TalkId(GuidV7.NewGuid());
        var talk = Domain.TalkManagement.Talk.Create(
            talkId,
            new TalkTitle(command.Title),
            new Abstract(command.Abstract),
            command.Tags.Select(t => new TalkTag(t)),
            speakerId,
            TalkDetails.FromOptional(command.Language, command.Level, command.OrganizerNotes)
        );

        await talkRepository.Save(talk);

        return talkId.Value.Value;
    }
}
