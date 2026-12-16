using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotRemoved;

public interface ITimeSlotRemovedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
