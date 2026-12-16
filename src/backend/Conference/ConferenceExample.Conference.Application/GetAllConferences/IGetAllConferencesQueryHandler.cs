using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetAllConferences;

public interface IGetAllConferencesQueryHandler
    : IHandler<GetAllConferencesQuery, (IReadOnlyList<GetAllConferencesDto> Items, int TotalCount)>;
