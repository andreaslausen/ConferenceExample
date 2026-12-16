using ConferenceExample.EventStore;

namespace ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileUpdated;

public interface ISpeakerProfileUpdatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
