using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

namespace ConferenceExample.Talk.Persistence.EventHandlers;

/// <summary>
/// What the handlers of the Conference BC's answers to a withdrawal request have in common: tell the
/// talk itself, on the write side. Not a handler itself — each event has its own.
///
/// The answers are raised by the Conference BC, so <c>storedEvent.AggregateId</c> is the
/// ConferenceId and the talk is identified by the payload. The aggregate ignores an answer to a
/// request that is not outstanding, which makes a repeated delivery harmless.
/// </summary>
public class TalkWithdrawalAnswer(ITalkRepository talkRepository)
{
    public async Task Apply(
        StoredEvent storedEvent,
        Action<TalkAggregate, ConferenceId, WithdrawalRequestId> answer
    )
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload?.RequestId is not { } requestId)
        {
            // Nothing was requested: the event is from before withdrawals were.
            return;
        }

        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(payload.TalkId)));
        if (talkResult.IsFailure)
        {
            // Only the talk itself can have asked, so this should not happen; retry.
            throw new InvalidOperationException(talkResult.Error.Message);
        }

        var talk = talkResult.Value;
        answer(
            talk,
            new ConferenceId(new GuidV7(storedEvent.AggregateId)),
            new WithdrawalRequestId(new GuidV7(requestId))
        );

        await talkRepository.Save(talk);
    }

    private record Payload(Guid TalkId, Guid? RequestId);
}
