using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationWithdrawn;

public interface ICoSpeakerInvitationWithdrawnEventHandler : IHandler<StoredEvent>;
