using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerRemoved;

public interface ICoSpeakerRemovedEventHandler : IHandler<StoredEvent>;
