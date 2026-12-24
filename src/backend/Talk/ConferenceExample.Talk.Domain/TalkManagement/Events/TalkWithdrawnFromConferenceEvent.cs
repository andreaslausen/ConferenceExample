using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

/// <summary>
/// This talk's submission to one conference is gone: the conference confirmed the speaker's request
/// (see <see cref="TalkWithdrawalRequestedEvent"/>). The talk itself stays and may be submitted to
/// that conference again. <paramref name="RequestId"/> is empty on events from before withdrawing
/// needed the conference's confirmation.
/// </summary>
public record TalkWithdrawnFromConferenceEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid ConferenceId,
    Guid? RequestId = null
) : IDomainEvent;
