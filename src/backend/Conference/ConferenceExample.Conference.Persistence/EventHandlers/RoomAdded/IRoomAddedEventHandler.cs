using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomAdded;

public interface IRoomAddedEventHandler : IHandler<StoredEvent>;
