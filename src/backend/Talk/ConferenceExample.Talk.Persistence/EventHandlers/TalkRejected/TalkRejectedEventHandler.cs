using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkRejected;

/// <summary>
/// The Conference BC's answer to a submission, projected back to the speaker, with the organizer's
/// reason if they gave one. It is raised by the Conference BC, so <c>storedEvent.AggregateId</c> is
/// the ConferenceId and the talk is identified by the payload's TalkId.
/// </summary>
public class TalkRejectedEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ITalkRejectedEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var reason = JsonSerializer.Deserialize<Payload>(storedEvent.Payload)?.Reason;

        return statusUpdater.Apply(
            storedEvent,
            SubmissionStatus.Rejected,
            reason: null,
            decisionReason: reason
        );
    }

    private record Payload(string? Reason);
}
