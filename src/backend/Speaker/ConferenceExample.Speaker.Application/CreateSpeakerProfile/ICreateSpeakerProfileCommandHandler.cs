using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.CreateSpeakerProfile;

public interface ICreateSpeakerProfileCommandHandler
    : IHandler<CreateSpeakerProfileCommand, SpeakerProfileCreatedDto>;
