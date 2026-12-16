using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Application.GetMyTalks;

public interface IGetMyTalksQueryHandler
    : IHandler<GetMyTalksQuery, Result<(IReadOnlyList<GetMyTalksDto> Items, int TotalCount)>>;
