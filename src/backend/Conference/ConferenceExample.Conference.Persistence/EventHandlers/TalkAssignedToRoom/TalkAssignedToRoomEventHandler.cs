using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkAssignedToRoom;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision.
/// </summary>
public class TalkAssignedToRoomEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkAssignedToRoomEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await updater.Apply(storedEvent, document =>
        {
            document.RoomId = payload.RoomId.ToString();
            document.RoomName = payload.RoomName;
        });
    }

    private record Payload(Guid RoomId, string RoomName);
}
