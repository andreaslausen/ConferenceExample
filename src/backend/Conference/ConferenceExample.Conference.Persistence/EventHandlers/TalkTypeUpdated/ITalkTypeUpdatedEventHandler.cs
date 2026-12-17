using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeUpdated;

public interface ITalkTypeUpdatedEventHandler : IHandler<StoredEvent>;
