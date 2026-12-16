using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomRemoved;

public interface IRoomRemovedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
