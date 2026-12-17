using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Domain.TalkManagement.Events;

public record CoSpeakerInvitationWithdrawnEvent(
    Guid AggregateId,
    DateTimeOffset OccurredAt,
    Guid CoSpeakerId
) : IDomainEvent;
