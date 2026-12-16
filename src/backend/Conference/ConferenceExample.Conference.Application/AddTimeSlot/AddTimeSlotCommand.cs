namespace ConferenceExample.Conference.Application.AddTimeSlot;

public record AddTimeSlotCommand(Guid ConferenceId, DateTimeOffset Start, DateTimeOffset End);
