using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAssignedToRoom;

public interface ITalkAssignedToRoomEventHandler : IHandler<StoredEvent>;
