using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkTagRemoved;

public interface ITalkTagRemovedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
