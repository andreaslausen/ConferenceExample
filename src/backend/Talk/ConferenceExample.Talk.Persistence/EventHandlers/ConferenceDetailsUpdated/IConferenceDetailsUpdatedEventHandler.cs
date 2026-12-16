using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceDetailsUpdated;

public interface IConferenceDetailsUpdatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
