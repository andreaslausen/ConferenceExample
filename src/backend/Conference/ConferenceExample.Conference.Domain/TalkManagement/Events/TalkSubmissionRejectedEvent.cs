using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <summary>
/// The conference turned a submission away. <c>Reason</c> is an English explanation;
/// <c>ReasonCode</c> names the <see cref="SubmissionRejectionReason"/> for consumers that present
/// their own text. Events stored before the code existed have none.
/// </summary>
public record TalkSubmissionRejectedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    string Reason,
    string? ReasonCode = null
) : IDomainEvent;
