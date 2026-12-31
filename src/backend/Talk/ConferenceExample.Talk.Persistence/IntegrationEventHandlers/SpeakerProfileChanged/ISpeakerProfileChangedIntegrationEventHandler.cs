using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;

public interface ISpeakerProfileChangedIntegrationEventHandler : IHandler<StoredEvent>;
