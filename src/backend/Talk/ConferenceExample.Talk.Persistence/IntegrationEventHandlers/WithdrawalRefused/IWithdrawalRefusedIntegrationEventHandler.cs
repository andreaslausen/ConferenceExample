using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.WithdrawalRefused;

public interface IWithdrawalRefusedIntegrationEventHandler : IHandler<StoredEvent>;
