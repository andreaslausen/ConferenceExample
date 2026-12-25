using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers;

/// <summary>
/// What the handlers of the Conference BC's answers to a withdrawal request have in common: tell the
/// talk itself, on the write side. Not a handler itself — each message has its own.
///
/// The aggregate ignores an answer to a request that is not outstanding, which makes a repeated
/// delivery harmless.
/// </summary>
public class TalkWithdrawalAnswer(ITalkRepository talkRepository)
{
    public async Task Apply(
        Guid talkId,
        Guid conferenceId,
        Guid requestId,
        Action<TalkAggregate, ConferenceId, WithdrawalRequestId> answer
    )
    {
        var talkResult = await talkRepository.GetById(new TalkId(new GuidV7(talkId)));
        if (talkResult.IsFailure)
        {
            // Only the talk itself can have asked, so this should not happen; retry.
            throw new InvalidOperationException(talkResult.Error.Message);
        }

        var talk = talkResult.Value;
        answer(
            talk,
            new ConferenceId(new GuidV7(conferenceId)),
            new WithdrawalRequestId(new GuidV7(requestId))
        );

        await talkRepository.Save(talk);
    }
}
