using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.AddCoSpeaker;

public interface IAddCoSpeakerCommandHandler
{
    Task<Result> Handle(AddCoSpeakerCommand command);
}
