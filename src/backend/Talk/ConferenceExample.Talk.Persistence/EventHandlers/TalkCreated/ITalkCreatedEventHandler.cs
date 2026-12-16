using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkCreated;

public interface ITalkCreatedEventHandler : IHandler<StoredEvent>;
