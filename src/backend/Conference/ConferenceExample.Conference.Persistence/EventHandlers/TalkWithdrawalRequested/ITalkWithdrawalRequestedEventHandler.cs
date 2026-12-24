using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawalRequested;

public interface ITalkWithdrawalRequestedEventHandler : IHandler<StoredEvent>;
