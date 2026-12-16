using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.SpeakerProfileCreated;

public interface ISpeakerProfileCreatedEventHandler : IHandler<StoredEvent>;
