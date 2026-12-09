namespace ConferenceExample.Talk.Application.RemoveCoSpeaker;

public interface IRemoveCoSpeakerCommandHandler
{
    Task Handle(RemoveCoSpeakerCommand command);
}
