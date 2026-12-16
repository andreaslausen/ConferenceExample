using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceStatusChanged;

public interface IConferenceStatusChangedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
