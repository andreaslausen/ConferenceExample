using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerAdded;

public interface ICoSpeakerAddedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
