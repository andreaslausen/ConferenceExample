using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <param name="Reason">
/// The organizer's reason for the rejection, if they gave one. Optional with a default, so events
/// stored before reasons existed read as "none".
/// </param>
public record TalkRejectedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    string? Reason = null
) : IDomainEvent;
