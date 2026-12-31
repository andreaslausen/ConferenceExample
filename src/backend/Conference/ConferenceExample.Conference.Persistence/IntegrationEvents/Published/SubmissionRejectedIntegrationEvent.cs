using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// The conference turned a submission away. <c>Reason</c> is an English explanation;
/// <c>ReasonCode</c> names the reason for consumers that present their own text.
/// </summary>
public record SubmissionRejectedIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    long SubmissionVersion,
    string Reason,
    string ReasonCode
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-rejected.v1";
}
