using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkScheduled;

public interface ITalkScheduledEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
