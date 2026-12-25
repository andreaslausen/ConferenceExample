using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionRegistered;

/// <summary>
/// The Conference BC's answer to a submission, projected back to the speaker: it is in review.
/// </summary>
public class SubmissionRegisteredIntegrationEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ISubmissionRegisteredIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<SubmissionRegisteredIntegrationEvent>(
            storedEvent
        );

        return statusUpdater.Apply(
            message.TalkId,
            message.ConferenceId,
            storedEvent.Version,
            SubmissionStatus.Submitted,
            submissionVersion: message.SubmissionVersion
        );
    }
}
