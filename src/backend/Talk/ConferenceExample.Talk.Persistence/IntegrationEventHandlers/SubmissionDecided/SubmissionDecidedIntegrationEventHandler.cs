using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionDecided;

/// <summary>
/// The organizer's decision on a submission, projected back to the speaker, with the reason for a
/// rejection if they gave one.
/// </summary>
public class SubmissionDecidedIntegrationEventHandler(TalkSubmissionStatusUpdater statusUpdater)
    : ISubmissionDecidedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<SubmissionDecidedIntegrationEvent>(
            storedEvent
        );

        return statusUpdater.Apply(
            message.TalkId,
            message.ConferenceId,
            storedEvent.Version,
            ToStatus(message.Decision),
            message.SubmissionVersion,
            decisionReason: message.Reason
        );
    }

    // The decisions are named in the contract; anything else is a contract break and fails.
    private static SubmissionStatus ToStatus(string decision) =>
        decision switch
        {
            nameof(SubmissionStatus.Accepted) => SubmissionStatus.Accepted,
            nameof(SubmissionStatus.Rejected) => SubmissionStatus.Rejected,
            nameof(SubmissionStatus.Waitlisted) => SubmissionStatus.Waitlisted,
            _ => throw new InvalidOperationException($"Unknown decision: {decision}"),
        };
}
