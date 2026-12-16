using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeDefined;

public interface ITalkTypeDefinedEventHandler : IHandler<StoredEvent>;
