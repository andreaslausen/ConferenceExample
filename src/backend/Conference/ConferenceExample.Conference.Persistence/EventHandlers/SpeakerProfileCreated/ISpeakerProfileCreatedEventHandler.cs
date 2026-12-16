using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileCreated;

public interface ISpeakerProfileCreatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
