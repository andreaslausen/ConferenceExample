using ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SubmissionWithdrawalRequested;

/// <summary>
/// A speaker asks for a submission back (Talk BC). The conference decides — see
/// <see cref="ConferenceTalkWithdrawal"/>.
/// </summary>
public class SubmissionWithdrawalRequestedIntegrationEventHandler(
    ConferenceTalkWithdrawal withdrawal
) : ISubmissionWithdrawalRequestedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message =
            IntegrationEventSerializer.Deserialize<SubmissionWithdrawalRequestedIntegrationEvent>(
                storedEvent
            );

        return withdrawal.Apply(message.ConferenceId, message.TalkId, message.RequestId);
    }
}
