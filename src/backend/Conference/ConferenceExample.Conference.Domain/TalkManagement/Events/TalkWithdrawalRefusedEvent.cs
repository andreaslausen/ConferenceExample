using ConferenceExample.Conference.Domain;

namespace ConferenceExample.Conference.Domain.TalkManagement.Events;

/// <summary>
/// The conference keeps a talk the speaker asked for, because it has accepted it. Answers the Talk
/// BC's <c>TalkWithdrawalRequestedEvent</c>; the counterpart is
/// <see cref="TalkSubmissionWithdrawnEvent"/>.
/// </summary>
public record TalkWithdrawalRefusedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid TalkId,
    Guid RequestId
) : IDomainEvent;
