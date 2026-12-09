namespace ConferenceExample.Talk.Application.AddCoSpeaker;

public interface IAddCoSpeakerCommandHandler
{
    Task Handle(AddCoSpeakerCommand command);
}
