using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Published;

/// <summary>
/// A speaker asks a conference for a submission back. The answer names <c>RequestId</c>.
/// </summary>
public record SubmissionWithdrawalRequestedIntegrationEvent(
    Guid TalkId,
    Guid ConferenceId,
    Guid RequestId
) : IIntegrationEvent
{
    public static string EventType => "talk.submission-withdrawal-requested.v1";
}
