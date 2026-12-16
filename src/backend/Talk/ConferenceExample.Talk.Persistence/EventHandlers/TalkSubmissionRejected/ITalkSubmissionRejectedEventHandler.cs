using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRejected;

public interface ITalkSubmissionRejectedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
