using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTimeSlots;

public interface IGetConferenceTimeSlotsQueryHandler
{
    Task<Result<IReadOnlyList<GetConferenceTimeSlotsDto>>> Handle(
        GetConferenceTimeSlotsQuery query
    );
}
