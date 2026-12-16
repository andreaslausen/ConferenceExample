using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceRenamed;

public interface IConferenceRenamedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
