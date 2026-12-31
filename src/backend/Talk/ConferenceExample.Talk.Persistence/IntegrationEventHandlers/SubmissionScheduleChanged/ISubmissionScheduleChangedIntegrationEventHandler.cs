using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionScheduleChanged;

public interface ISubmissionScheduleChangedIntegrationEventHandler : IHandler<StoredEvent>;
