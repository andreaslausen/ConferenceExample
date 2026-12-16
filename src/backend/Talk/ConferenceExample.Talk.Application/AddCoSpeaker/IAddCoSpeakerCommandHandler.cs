using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.AddCoSpeaker;

public interface IAddCoSpeakerCommandHandler : IHandler<AddCoSpeakerCommand, Result>;
