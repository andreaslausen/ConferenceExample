using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

public record RoomAddedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid RoomId,
    string RoomName,
    int? Capacity = null
) : IDomainEvent;
