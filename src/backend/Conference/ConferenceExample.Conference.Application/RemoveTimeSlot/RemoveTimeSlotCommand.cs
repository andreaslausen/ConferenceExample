namespace ConferenceExample.Conference.Application.RemoveTimeSlot;

public record RemoveTimeSlotCommand(Guid ConferenceId, Guid TimeSlotId);
