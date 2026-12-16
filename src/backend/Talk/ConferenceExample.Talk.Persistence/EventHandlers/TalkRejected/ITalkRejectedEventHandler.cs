using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkRejected;

public interface ITalkRejectedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
