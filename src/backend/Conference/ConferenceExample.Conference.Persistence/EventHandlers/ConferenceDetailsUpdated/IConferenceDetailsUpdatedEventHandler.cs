using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDetailsUpdated;

public interface IConferenceDetailsUpdatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
