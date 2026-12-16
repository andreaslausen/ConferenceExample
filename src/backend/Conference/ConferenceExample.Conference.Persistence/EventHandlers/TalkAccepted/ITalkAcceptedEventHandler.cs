using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkAccepted;

public interface ITalkAcceptedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
