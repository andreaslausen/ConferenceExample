using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkCreated;

public interface ITalkCreatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
