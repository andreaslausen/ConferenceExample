using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWaitlisted;

public interface ITalkWaitlistedEventHandler : IHandler<StoredEvent>;
