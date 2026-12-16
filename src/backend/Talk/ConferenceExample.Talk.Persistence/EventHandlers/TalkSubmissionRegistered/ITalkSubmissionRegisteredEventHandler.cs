using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRegistered;

public interface ITalkSubmissionRegisteredEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
