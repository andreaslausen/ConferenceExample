using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetTalkSubmissions;

public interface IGetTalkSubmissionsQueryHandler
{
    Task<Result<IReadOnlyList<GetTalkSubmissionsDto>>> Handle(GetTalkSubmissionsQuery query);
}
