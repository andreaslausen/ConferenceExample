using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRefused;

public interface ITalkWithdrawalRefusedEventHandler : IHandler<StoredEvent>;
