namespace ConferenceExample.Conference.Application.GetConferenceTimeSlots;

public record GetConferenceTimeSlotsDto(Guid Id, DateTimeOffset Start, DateTimeOffset End);
