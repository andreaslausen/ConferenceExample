using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkTagAdded;

public interface ITalkTagAddedEventHandler : IHandler<StoredEvent>;
