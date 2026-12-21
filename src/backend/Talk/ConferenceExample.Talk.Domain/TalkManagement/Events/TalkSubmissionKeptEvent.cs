using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

/// <summary>
/// The conference refused to give the submission back, so the talk keeps it. The speaker may ask
/// again, for instance after the organizer has changed their decision.
/// </summary>
public record TalkSubmissionKeptEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid ConferenceId,
    Guid RequestId
) : IDomainEvent;
