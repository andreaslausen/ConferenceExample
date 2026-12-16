using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetMyConferences;

public interface IGetMyConferencesQueryHandler
    : IHandler<GetMyConferencesQuery, (IReadOnlyList<GetMyConferencesDto> Items, int TotalCount)>;
