using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRejected;

/// <summary>
/// The Conference BC's answer to a submission, projected back to the speaker. It is raised by the
/// Conference BC, so <c>storedEvent.AggregateId</c> is the ConferenceId and the talk is identified
/// by the payload's TalkId.
/// </summary>
public class TalkSubmissionRejectedEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ITalkSubmissionRejectedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await statusUpdater.Apply(
            storedEvent,
            SubmissionStatus.Failed,
            payload.Reason,
            payload.ReasonCode
        );
    }

    private record Payload(Guid TalkId, string Reason, string? ReasonCode);
}
