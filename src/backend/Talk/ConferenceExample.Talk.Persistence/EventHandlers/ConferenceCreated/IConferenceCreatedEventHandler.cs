using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceCreated;

public interface IConferenceCreatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
