using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceCreated;

public interface IConferenceCreatedEventHandler : IHandler<StoredEvent>;
