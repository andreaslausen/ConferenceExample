using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

public record RoomUpdatedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid RoomId,
    string RoomName,
    int? Capacity
) : IDomainEvent;
