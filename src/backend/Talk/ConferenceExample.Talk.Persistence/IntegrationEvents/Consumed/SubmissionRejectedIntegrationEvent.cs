using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: it turned a submission away.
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
