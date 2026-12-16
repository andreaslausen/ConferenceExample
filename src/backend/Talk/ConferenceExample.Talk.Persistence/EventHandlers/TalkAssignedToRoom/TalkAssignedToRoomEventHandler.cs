using System.Text.Json;
using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkAssignedToRoom;

/// <summary>
/// The room the conference put a submitted talk in, projected back to the speaker.
/// </summary>
public class TalkAssignedToRoomEventHandler(TalkSubmissionScheduleUpdater scheduleUpdater)
    : ITalkAssignedToRoomEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await scheduleUpdater.Apply(storedEvent, document => document.RoomName = payload.RoomName);
    }

    private record Payload(string RoomName);
}
