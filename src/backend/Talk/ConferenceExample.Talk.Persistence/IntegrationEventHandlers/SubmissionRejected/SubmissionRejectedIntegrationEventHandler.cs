using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionRejected;

/// <summary>
/// The Conference BC turned the submission away, projected back to the speaker with the reason.
/// </summary>
public class SubmissionRejectedIntegrationEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ISubmissionRejectedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<SubmissionRejectedIntegrationEvent>(
            storedEvent
        );

        return statusUpdater.Apply(
            message.TalkId,
            message.ConferenceId,
            storedEvent.Version,
            SubmissionStatus.Failed,
            submissionVersion: message.SubmissionVersion,
            reason: message.Reason,
            reasonCode: message.ReasonCode
        );
    }
}
