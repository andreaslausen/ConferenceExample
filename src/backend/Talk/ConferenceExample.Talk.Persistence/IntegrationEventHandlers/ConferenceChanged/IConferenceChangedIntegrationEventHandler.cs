using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.ConferenceChanged;

public interface IConferenceChangedIntegrationEventHandler : IHandler<StoredEvent>;
