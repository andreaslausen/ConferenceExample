using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionRegistered;

public interface ISubmissionRegisteredIntegrationEventHandler : IHandler<StoredEvent>;
