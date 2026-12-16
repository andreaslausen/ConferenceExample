using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetTalkSubmissions;

public interface IGetTalkSubmissionsQueryHandler
    : IHandler<GetTalkSubmissionsQuery, Result<IReadOnlyList<GetTalkSubmissionsDto>>>;
