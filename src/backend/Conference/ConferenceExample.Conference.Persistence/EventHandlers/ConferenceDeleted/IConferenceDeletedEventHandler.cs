using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDeleted;

public interface IConferenceDeletedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
