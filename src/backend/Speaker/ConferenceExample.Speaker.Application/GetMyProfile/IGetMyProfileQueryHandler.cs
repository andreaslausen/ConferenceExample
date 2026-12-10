using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.GetMyProfile;

public interface IGetMyProfileQueryHandler
{
    Task<Result<GetMyProfileDto>> Handle(GetMyProfileQuery query);
}
