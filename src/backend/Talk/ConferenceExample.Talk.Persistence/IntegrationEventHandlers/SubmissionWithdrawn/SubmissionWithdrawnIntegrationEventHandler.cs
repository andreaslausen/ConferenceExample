using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionWithdrawn;

/// <summary>
/// The conference gave the submission back (Conference BC), so the talk forgets it.
/// </summary>
public class SubmissionWithdrawnIntegrationEventHandler(TalkWithdrawalAnswer withdrawalAnswer)
    : ISubmissionWithdrawnIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<SubmissionWithdrawnIntegrationEvent>(
            storedEvent
        );

        return withdrawalAnswer.Apply(
            message.TalkId,
            message.ConferenceId,
            message.RequestId,
            (talk, conferenceId, requestId) => talk.ConfirmWithdrawal(conferenceId, requestId)
        );
    }
}
