using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkSubmittedToConference;

public interface ITalkSubmittedToConferenceEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
