using System.Text.Json;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawalRequested;

/// <summary>
/// A speaker asks for a submission back (Talk BC). The conference decides — see
/// <see cref="ConferenceTalkWithdrawal"/>.
/// </summary>
public class TalkWithdrawalRequestedEventHandler(ConferenceTalkWithdrawal withdrawal)
    : ITalkWithdrawalRequestedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        // The Talk BC raised this on the talk's own stream, so the aggregate id is the talk.
        await withdrawal.Apply(payload.ConferenceId, storedEvent.AggregateId, payload.RequestId);
    }

    private record Payload(Guid ConferenceId, Guid RequestId);
}
