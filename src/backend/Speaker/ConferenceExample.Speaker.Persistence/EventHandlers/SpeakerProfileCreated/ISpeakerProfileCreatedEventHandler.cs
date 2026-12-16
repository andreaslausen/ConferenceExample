using ConferenceExample.EventStore;

namespace ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileCreated;

public interface ISpeakerProfileCreatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
