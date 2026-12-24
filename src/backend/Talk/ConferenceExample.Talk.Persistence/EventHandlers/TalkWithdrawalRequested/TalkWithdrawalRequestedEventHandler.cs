using System.Text.Json;
using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRequested;

/// <summary>
/// The speaker asked for a submission back; it waits for the conference's answer.
/// </summary>
public class TalkWithdrawalRequestedEventHandler(TalkWithdrawalRequestUpdater updater)
    : ITalkWithdrawalRequestedEventHandler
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
            requested: true
        );
    }

    private record Payload(Guid ConferenceId);
}
