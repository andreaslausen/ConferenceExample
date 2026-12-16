using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceDetailsUpdated;

public interface IConferenceDetailsUpdatedEventHandler : IHandler<StoredEvent>;
