using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkAssignedToRoom;

public interface ITalkAssignedToRoomEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
