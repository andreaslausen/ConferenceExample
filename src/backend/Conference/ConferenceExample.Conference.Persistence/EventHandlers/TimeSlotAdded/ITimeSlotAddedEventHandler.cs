using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotAdded;

public interface ITimeSlotAddedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
