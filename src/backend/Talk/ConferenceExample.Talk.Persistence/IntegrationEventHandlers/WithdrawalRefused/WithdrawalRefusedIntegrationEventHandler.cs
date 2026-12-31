using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.WithdrawalRefused;

/// <summary>
/// The conference keeps the talk (Conference BC), so the talk keeps the submission.
/// </summary>
public class WithdrawalRefusedIntegrationEventHandler(TalkWithdrawalAnswer withdrawalAnswer)
    : IWithdrawalRefusedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<WithdrawalRefusedIntegrationEvent>(
            storedEvent
        );

        return withdrawalAnswer.Apply(
            message.TalkId,
            message.ConferenceId,
            message.RequestId,
            (talk, conferenceId, requestId) => talk.KeepSubmission(conferenceId, requestId)
        );
    }
}
