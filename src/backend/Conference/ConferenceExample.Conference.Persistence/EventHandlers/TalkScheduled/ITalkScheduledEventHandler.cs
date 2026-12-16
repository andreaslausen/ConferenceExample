using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkScheduled;

public interface ITalkScheduledEventHandler : IHandler<StoredEvent>;
