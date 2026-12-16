using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceCreated;

public interface IConferenceCreatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
