using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkTagAdded;

public interface ITalkTagAddedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
