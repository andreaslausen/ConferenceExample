using System.Text.Json;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawnFromConference;

/// <summary>
/// Only for withdrawals from before they needed the conference's confirmation: such an event, if it
/// has not been delivered yet, is still the request to take the talk out. Today the Talk BC raises it
/// after the conference has already answered (it then carries the request's id), so there is
/// nothing left to do.
/// </summary>
public class TalkWithdrawnFromConferenceEventHandler(ConferenceTalkWithdrawal withdrawal)
    : ITalkWithdrawnFromConferenceEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null || payload.RequestId is not null)
            return;

        // There is no request id to answer, so the event's own id stands in for it.
        await withdrawal.Apply(payload.ConferenceId, storedEvent.AggregateId, storedEvent.Id);
    }

    private record Payload(Guid ConferenceId, Guid? RequestId);
}
