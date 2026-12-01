using ConferenceExample.Speaker.Application.CreateSpeakerProfile;
using ConferenceExample.Speaker.Application.GetMyProfile;
using ConferenceExample.Speaker.Application.GetSpeakerById;
using ConferenceExample.Speaker.Application.UpdateSpeakerProfile;
using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application;

public class SpeakerService(
    ICreateSpeakerProfileCommandHandler createSpeakerProfileCommandHandler,
    IUpdateSpeakerProfileCommandHandler updateSpeakerProfileCommandHandler,
    IGetMyProfileQueryHandler getMyProfileQueryHandler,
    IGetSpeakerByIdQueryHandler getSpeakerByIdQueryHandler
) : ISpeakerService
{
    public async Task<SpeakerProfileCreatedDto> CreateProfile(CreateSpeakerProfileDto dto)
    {
        var command = new CreateSpeakerProfileCommand(dto.FirstName, dto.LastName, dto.Biography);
        return await createSpeakerProfileCommandHandler.Handle(command);
    }

    public async Task<Result> UpdateProfile(UpdateSpeakerProfileDto dto)
    {
        var command = new UpdateSpeakerProfileCommand(dto.FirstName, dto.LastName, dto.Biography);
        return await updateSpeakerProfileCommandHandler.Handle(command);
    }

    public async Task<Result<GetMyProfileDto>> GetMyProfile()
    {
        return await getMyProfileQueryHandler.Handle(new GetMyProfileQuery());
    }

    public async Task<Result<GetSpeakerByIdDto>> GetSpeakerById(Guid speakerId)
    {
        return await getSpeakerByIdQueryHandler.Handle(new GetSpeakerByIdQuery(speakerId));
    }
}
