using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.RemoveCoSpeaker;

public interface IRemoveCoSpeakerCommandHandler : IHandler<RemoveCoSpeakerCommand, Result>;
