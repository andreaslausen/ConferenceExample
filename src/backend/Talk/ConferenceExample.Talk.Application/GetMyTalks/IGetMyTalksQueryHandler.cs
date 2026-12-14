using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetMyTalks;

public interface IGetMyTalksQueryHandler
{
    Task<Result<(IReadOnlyList<GetMyTalksDto> Items, int TotalCount)>> Handle(
        GetMyTalksQuery query
    );
}
