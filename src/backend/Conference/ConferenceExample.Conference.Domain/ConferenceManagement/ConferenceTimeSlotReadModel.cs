namespace ConferenceExample.Conference.Domain.ConferenceManagement;

public record ConferenceTimeSlotReadModel(Guid Id, DateTimeOffset Start, DateTimeOffset End);
