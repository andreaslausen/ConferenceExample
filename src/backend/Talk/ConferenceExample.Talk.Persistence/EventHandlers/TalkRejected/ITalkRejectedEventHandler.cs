using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkRejected;

public interface ITalkRejectedEventHandler : IHandler<StoredEvent>;
