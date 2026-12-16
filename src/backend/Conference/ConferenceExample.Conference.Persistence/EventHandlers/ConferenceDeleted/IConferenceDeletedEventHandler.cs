using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDeleted;

public interface IConferenceDeletedEventHandler : IHandler<StoredEvent>;
