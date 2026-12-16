using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.UpdateSpeakerProfile;

public interface IUpdateSpeakerProfileCommandHandler
    : IHandler<UpdateSpeakerProfileCommand, Result>;
