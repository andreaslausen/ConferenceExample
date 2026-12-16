using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceTimeSlots;

public interface IGetConferenceTimeSlotsQueryHandler
    : IHandler<GetConferenceTimeSlotsQuery, Result<IReadOnlyList<GetConferenceTimeSlotsDto>>>;
