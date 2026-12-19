using System.Text.Json;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkRejected;

/// <summary>
/// Keeps the conference's view of the talk in step with the conference's own decision, including
/// the organizer's reason if they gave one.
/// </summary>
public class TalkRejectedEventHandler(ConferenceTalkDocumentUpdater updater)
    : ITalkRejectedEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var reason = JsonSerializer.Deserialize<Payload>(storedEvent.Payload)?.Reason;

        return updater.Apply(storedEvent, document =>
        {
            document.Status = TalkStatus.Rejected.ToString();
            document.DecisionReason = reason;
        });
    }

    private record Payload(string? Reason);
}
