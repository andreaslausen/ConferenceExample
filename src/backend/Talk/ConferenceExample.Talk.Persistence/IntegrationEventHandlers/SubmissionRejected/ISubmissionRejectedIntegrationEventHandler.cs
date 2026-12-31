using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionRejected;

public interface ISubmissionRejectedIntegrationEventHandler : IHandler<StoredEvent>;
