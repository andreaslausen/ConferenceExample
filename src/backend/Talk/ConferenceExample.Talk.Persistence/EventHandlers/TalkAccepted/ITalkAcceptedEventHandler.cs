using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAccepted;

public interface ITalkAcceptedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
