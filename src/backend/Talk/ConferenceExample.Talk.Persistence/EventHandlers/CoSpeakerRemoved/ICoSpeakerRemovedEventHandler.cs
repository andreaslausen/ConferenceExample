using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerRemoved;

public interface ICoSpeakerRemovedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
