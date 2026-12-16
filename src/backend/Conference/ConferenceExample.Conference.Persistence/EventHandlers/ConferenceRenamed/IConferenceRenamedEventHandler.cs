using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceRenamed;

public interface IConferenceRenamedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
