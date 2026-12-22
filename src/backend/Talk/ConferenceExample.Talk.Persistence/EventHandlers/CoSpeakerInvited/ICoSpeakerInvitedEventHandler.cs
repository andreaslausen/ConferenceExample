using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvited;

public interface ICoSpeakerInvitedEventHandler : IHandler<StoredEvent>;
