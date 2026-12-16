using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTalks;

public interface IGetConferenceTalksQueryHandler
    : IHandler<
        GetConferenceTalksQuery,
        Result<(IReadOnlyList<GetConferenceTalksDto> Items, int TotalCount)>
    >;
