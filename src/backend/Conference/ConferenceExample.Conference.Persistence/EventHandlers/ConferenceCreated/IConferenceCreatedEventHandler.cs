using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceCreated;

public interface IConferenceCreatedEventHandler : IHandler<StoredEvent>;
