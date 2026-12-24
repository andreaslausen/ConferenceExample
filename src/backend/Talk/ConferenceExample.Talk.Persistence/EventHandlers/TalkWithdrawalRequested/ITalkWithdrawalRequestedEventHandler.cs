using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRequested;

public interface ITalkWithdrawalRequestedEventHandler : IHandler<StoredEvent>;
