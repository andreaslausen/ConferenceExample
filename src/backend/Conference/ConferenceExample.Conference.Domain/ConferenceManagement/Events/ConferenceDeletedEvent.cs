using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

public record ConferenceDeletedEvent(Guid AggregateId, DateTimeOffset OccurredAt) : IDomainEvent;
