using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <summary>
/// The conference turned a submission away. <c>Reason</c> is an English explanation;
/// <c>ReasonCode</c> names the <see cref="SubmissionRejectionReason"/> for consumers that present
/// their own text. <c>SubmissionVersion</c> names the submission it answers (see
/// <see cref="TalkManagement.SubmissionVersion"/>). Older events have neither.
/// </summary>
public record TalkSubmissionRejectedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    string Reason,
    string? ReasonCode = null,
    long? SubmissionVersion = null
) : IDomainEvent;
