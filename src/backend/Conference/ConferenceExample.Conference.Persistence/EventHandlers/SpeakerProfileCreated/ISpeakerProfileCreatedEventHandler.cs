using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileCreated;

public interface ISpeakerProfileCreatedEventHandler : IHandler<StoredEvent>;
