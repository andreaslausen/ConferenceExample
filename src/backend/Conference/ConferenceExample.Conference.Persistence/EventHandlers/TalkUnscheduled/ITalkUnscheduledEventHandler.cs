using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkUnscheduled;

public interface ITalkUnscheduledEventHandler : IHandler<StoredEvent>;
