using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application;

public interface ISpeakerService
{
    Task<SpeakerProfileCreatedDto> CreateProfile(CreateSpeakerProfileDto dto);
    Task<Result> UpdateProfile(UpdateSpeakerProfileDto dto);
    Task<GetMyProfileDto?> GetMyProfile();
    Task<GetSpeakerByIdDto?> GetSpeakerById(Guid speakerId);
}
