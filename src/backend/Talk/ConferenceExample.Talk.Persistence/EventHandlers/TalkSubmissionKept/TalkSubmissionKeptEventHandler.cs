using System.Text.Json;
using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionKept;

/// <summary>
/// The conference refused to give the submission back; it is an ordinary submission again.
/// </summary>
public class TalkSubmissionKeptEventHandler(TalkWithdrawalRequestUpdater updater)
    : ITalkSubmissionKeptEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await updater.Apply(
            storedEvent.AggregateId,
            payload.ConferenceId,
            storedEvent.Version,
            requested: false,
            refusedAt: storedEvent.OccurredAt
        );
    }

    private record Payload(Guid ConferenceId);
}
