using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.ConferenceManagement.Events;

public record TalkTypeUpdatedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkTypeId,
    string TalkTypeName,
    int TalkTypeDurationInMinutes
) : IDomainEvent;
