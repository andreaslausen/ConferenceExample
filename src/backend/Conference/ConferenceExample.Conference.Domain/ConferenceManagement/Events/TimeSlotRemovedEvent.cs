using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

public record TimeSlotRemovedEvent(Guid AggregateId, DateTimeOffset OccurredAt, Guid TimeSlotId)
    : IDomainEvent;
