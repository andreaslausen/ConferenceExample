using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.SearchSpeakers;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application;

public interface ISpeakerService
{
    Task<SpeakerProfileCreatedDto> CreateProfile(CreateSpeakerProfileDto dto);
    Task<Result> UpdateProfile(UpdateSpeakerProfileDto dto);
    Task<Result<GetMyProfileDto>> GetMyProfile();
    Task<Result<GetSpeakerByIdDto>> GetSpeakerById(Guid speakerId);
    Task<Result<(IReadOnlyList<SearchSpeakersDto> Items, int TotalCount)>> SearchSpeakers(
        string query,
        int page,
        int pageSize
    );
}
