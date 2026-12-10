using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.RemoveCoSpeaker;

public interface IRemoveCoSpeakerCommandHandler
{
    Task<Result> Handle(RemoveCoSpeakerCommand command);
}
