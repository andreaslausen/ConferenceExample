using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileUpdated;

public interface ISpeakerProfileUpdatedEventHandler
{
    Task Handle(StoredEvent storedEvent);
}
