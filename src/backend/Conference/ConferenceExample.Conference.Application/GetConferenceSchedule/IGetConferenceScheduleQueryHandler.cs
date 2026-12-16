using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceSchedule;

public interface IGetConferenceScheduleQueryHandler
    : IHandler<GetConferenceScheduleQuery, Result<IReadOnlyList<GetConferenceScheduleDto>>>;
