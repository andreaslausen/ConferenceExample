using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileCreated;

public interface ISpeakerProfileCreatedEventHandler : IHandler<StoredEvent>;
