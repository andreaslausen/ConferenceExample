using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;

public interface ISpeakerProfileChangedIntegrationEventHandler : IHandler<StoredEvent>;
