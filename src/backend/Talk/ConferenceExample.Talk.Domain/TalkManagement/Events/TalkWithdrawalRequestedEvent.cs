using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

/// <summary>
/// The speaker asks to take this talk's submission to one conference back. Whether that is still
/// possible is the conference's decision, so the talk keeps the submission until the conference has
/// answered. <paramref name="RequestId"/> ties the answer to this request.
/// </summary>
public record TalkWithdrawalRequestedEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid ConferenceId,
    Guid RequestId
) : IDomainEvent;
