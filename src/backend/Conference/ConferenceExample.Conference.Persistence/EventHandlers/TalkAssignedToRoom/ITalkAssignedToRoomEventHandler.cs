using ConferenceExample.Conference.Domain;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkAssignedToRoom;

public interface ITalkAssignedToRoomEventHandler : IHandler<StoredEvent>;
