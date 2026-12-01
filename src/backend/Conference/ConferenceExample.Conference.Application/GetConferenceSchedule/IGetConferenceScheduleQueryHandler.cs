using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceSchedule;

public interface IGetConferenceScheduleQueryHandler
{
    Task<Result<IReadOnlyList<GetConferenceScheduleDto>>> Handle(GetConferenceScheduleQuery query);
}
