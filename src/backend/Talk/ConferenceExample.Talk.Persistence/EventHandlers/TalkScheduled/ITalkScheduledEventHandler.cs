using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkScheduled;

public interface ITalkScheduledEventHandler : IHandler<StoredEvent>;
