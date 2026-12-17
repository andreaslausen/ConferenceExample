using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkUnscheduled;

public interface ITalkUnscheduledEventHandler : IHandler<StoredEvent>;
