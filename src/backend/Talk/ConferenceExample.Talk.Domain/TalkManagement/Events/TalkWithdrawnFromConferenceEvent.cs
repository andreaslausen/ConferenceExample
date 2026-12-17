using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

/// <summary>
/// The speaker takes this talk's submission back from one conference. The talk itself stays; the
/// conference removes the submission from its list of talks (if it registered it at all) and the
/// talk may be submitted to that conference again.
/// </summary>
public record TalkWithdrawnFromConferenceEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid ConferenceId
) : IDomainEvent;
