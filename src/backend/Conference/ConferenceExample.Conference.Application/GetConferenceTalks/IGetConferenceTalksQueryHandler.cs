using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public interface IGetConferenceTalksQueryHandler
{
    Task<Result<(IReadOnlyList<GetConferenceTalksDto> Items, int TotalCount)>> Handle(
        GetConferenceTalksQuery query
    );
}
