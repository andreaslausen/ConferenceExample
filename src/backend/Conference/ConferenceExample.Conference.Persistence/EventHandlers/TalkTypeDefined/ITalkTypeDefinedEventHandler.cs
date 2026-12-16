using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeDefined;

public interface ITalkTypeDefinedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
