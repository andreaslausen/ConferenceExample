using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.UpdateSpeakerProfile;

public interface IUpdateSpeakerProfileCommandHandler
{
    Task<Result> Handle(UpdateSpeakerProfileCommand command);
}
