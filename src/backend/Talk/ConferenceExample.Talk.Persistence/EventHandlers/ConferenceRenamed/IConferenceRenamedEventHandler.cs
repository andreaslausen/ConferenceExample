using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceRenamed;

public interface IConferenceRenamedEventHandler : IHandler<StoredEvent>;
