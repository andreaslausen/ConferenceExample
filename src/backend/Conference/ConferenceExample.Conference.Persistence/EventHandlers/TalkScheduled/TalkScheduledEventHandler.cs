using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkScheduled;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision.
/// </summary>
public class TalkScheduledEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkScheduledEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await updater.Apply(storedEvent, document =>
        {
            document.SlotStart = payload.TalkStart;
            document.SlotEnd = payload.TalkEnd;
        });
    }

    private record Payload(DateTimeOffset TalkStart, DateTimeOffset TalkEnd);
}
