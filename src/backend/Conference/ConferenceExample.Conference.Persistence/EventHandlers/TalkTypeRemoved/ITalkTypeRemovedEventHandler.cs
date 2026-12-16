using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeRemoved;

public interface ITalkTypeRemovedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
