using System.Text.Json;
using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkScheduled;

/// <summary>
/// The conference's schedule for a submitted talk, projected back to the speaker.
/// </summary>
public class TalkScheduledEventHandler(TalkSubmissionScheduleUpdater scheduleUpdater)
    : ITalkScheduledEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await scheduleUpdater.Apply(storedEvent, document =>
        {
            document.SlotStart = payload.TalkStart;
            document.SlotEnd = payload.TalkEnd;
        });
    }

    private record Payload(DateTimeOffset TalkStart, DateTimeOffset TalkEnd);
}
