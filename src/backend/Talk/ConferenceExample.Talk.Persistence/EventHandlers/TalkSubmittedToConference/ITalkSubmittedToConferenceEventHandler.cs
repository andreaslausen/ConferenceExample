using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmittedToConference;

public interface ITalkSubmittedToConferenceEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
