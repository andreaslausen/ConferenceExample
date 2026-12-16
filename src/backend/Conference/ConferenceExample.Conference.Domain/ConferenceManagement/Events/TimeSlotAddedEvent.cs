using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

public record TimeSlotAddedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TimeSlotId,
    DateTimeOffset SlotStart,
    DateTimeOffset SlotEnd
) : IDomainEvent;
