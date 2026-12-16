using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceRenamed;

public interface IConferenceRenamedEventHandler : IHandler<StoredEvent>;
