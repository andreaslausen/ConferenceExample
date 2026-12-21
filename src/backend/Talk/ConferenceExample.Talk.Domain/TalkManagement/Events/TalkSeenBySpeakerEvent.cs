using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

public record TalkSeenBySpeakerEvent(Guid AggregateId, DateTimeOffset OccurredAt, Guid SpeakerId)
    : IDomainEvent;
