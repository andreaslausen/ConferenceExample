using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;

namespace ConferenceExample.Speaker.Application.GetMyProfile;

public class GetMyProfileQueryHandler(
    ISpeakerReadModelRepository speakerReadModelRepository,
    ICurrentUserService currentUserService
) : IGetMyProfileQueryHandler
{
    public async Task<Result<GetMyProfileDto>> Handle(GetMyProfileQuery query)
    {
        var userId = new UserId(new GuidV7(currentUserService.GetCurrentUserId()));

        var speakerResult = await speakerReadModelRepository.GetByUserId(userId);
        if (speakerResult.IsFailure)
        {
            return speakerResult.Error;
        }

        var speaker = speakerResult.Value;

        return new GetMyProfileDto(
            speaker.Id,
            speaker.FirstName,
            speaker.LastName,
            speaker.Biography,
            speaker.Company,
            speaker.Website,
            speaker.Links ?? []
        );
    }
}
