using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.RoomRemoved;

public interface IRoomRemovedEventHandler : IHandler<StoredEvent>;
