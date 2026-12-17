using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomUpdated;

public interface IRoomUpdatedEventHandler : IHandler<StoredEvent>;
