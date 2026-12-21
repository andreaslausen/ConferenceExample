using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <summary>
/// The conference gave a submission back to the speaker who asked for it, so the talk is no longer
/// part of this conference (no review, no schedule, no program). Answers the Talk BC's
/// <c>TalkWithdrawalRequestedEvent</c>; the counterpart is <see cref="TalkWithdrawalRefusedEvent"/>.
/// <paramref name="RequestId"/> is empty on events from before withdrawals were requested.
/// </summary>
public record TalkSubmissionWithdrawnEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    Guid? RequestId = null
) : IDomainEvent;
