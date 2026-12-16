using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDetailsUpdated;

public interface IConferenceDetailsUpdatedEventHandler : IHandler<StoredEvent>;
