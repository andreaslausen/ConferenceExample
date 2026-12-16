using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.SpeakerProfileCreated;

public interface ISpeakerProfileCreatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
