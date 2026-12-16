using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Application.GetConferenceProgramCalendar;

/// <summary>Answers with the program as an iCalendar (RFC 5545) document.</summary>
public interface IGetConferenceProgramCalendarQueryHandler
    : IHandler<GetConferenceProgramCalendarQuery, Result<string>>;
