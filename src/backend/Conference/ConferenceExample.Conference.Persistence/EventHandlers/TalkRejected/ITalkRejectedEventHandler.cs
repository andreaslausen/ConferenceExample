using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkRejected;

public interface ITalkRejectedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
