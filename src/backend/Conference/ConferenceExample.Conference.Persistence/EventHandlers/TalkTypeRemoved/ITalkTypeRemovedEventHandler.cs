using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeRemoved;

public interface ITalkTypeRemovedEventHandler : IHandler<StoredEvent>;
