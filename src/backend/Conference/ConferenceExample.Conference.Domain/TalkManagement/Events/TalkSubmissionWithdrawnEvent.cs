using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <summary>
/// The speaker took a registered submission back, so the talk is no longer part of this conference
/// (no review, no schedule, no program). Answers the Talk BC's <c>TalkWithdrawnFromConferenceEvent</c>.
/// </summary>
public record TalkSubmissionWithdrawnEvent(Guid AggregateId, DateTimeOffset OccurredAt, Guid TalkId)
    : IDomainEvent;
