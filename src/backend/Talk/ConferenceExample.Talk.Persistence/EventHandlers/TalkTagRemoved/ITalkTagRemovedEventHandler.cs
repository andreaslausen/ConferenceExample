using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkTagRemoved;

public interface ITalkTagRemovedEventHandler : IHandler<StoredEvent>;
