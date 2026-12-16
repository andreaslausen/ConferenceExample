using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkDeleted;

public interface ITalkDeletedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
