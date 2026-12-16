using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.GetMyProfile;

public interface IGetMyProfileQueryHandler : IHandler<GetMyProfileQuery, Result<GetMyProfileDto>>;
