using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionDecided;

public interface ISubmissionDecidedIntegrationEventHandler : IHandler<StoredEvent>;
