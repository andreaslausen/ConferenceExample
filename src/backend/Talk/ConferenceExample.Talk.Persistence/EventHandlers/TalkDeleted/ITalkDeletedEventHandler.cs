using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkDeleted;

public interface ITalkDeletedEventHandler : IHandler<StoredEvent>;
