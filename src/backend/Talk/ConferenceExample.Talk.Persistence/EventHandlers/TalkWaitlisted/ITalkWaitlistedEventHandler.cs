using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWaitlisted;

public interface ITalkWaitlistedEventHandler : IHandler<StoredEvent>;
