using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers.TalkSubmitted;

public interface ITalkSubmittedIntegrationEventHandler : IHandler<StoredEvent>;
