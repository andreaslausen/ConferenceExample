using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomAdded;

public interface IRoomAddedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
