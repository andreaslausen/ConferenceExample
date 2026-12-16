using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileUpdated;

public interface ISpeakerProfileUpdatedEventHandler : IHandler<StoredEvent>;
