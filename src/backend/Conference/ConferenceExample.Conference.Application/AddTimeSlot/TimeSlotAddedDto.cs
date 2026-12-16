namespace ConferenceExample.Conference.Application.AddTimeSlot;

public record TimeSlotAddedDto(Guid TimeSlotId, DateTimeOffset Start, DateTimeOffset End);
