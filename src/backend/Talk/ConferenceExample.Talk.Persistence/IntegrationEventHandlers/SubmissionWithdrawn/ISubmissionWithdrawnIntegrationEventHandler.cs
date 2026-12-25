using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionWithdrawn;

public interface ISubmissionWithdrawnIntegrationEventHandler : IHandler<StoredEvent>;
