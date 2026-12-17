using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetTalkNotifications;

public interface IGetTalkNotificationsQueryHandler
    : IHandler<GetTalkNotificationsQuery, Result<GetTalkNotificationsDto>>;
