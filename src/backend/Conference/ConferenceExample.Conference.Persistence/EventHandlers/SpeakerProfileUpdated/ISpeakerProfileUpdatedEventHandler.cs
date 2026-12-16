using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileUpdated;

public interface ISpeakerProfileUpdatedEventHandler : IHandler<StoredEvent>;
