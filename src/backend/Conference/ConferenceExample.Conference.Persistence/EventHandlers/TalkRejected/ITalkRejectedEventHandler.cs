using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkRejected;

public interface ITalkRejectedEventHandler : IHandler<StoredEvent>;
