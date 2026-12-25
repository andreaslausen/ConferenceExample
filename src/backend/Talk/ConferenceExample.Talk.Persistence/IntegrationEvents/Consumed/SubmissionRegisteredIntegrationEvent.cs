using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: it received a submission.
/// </summary>
public record SubmissionRegisteredIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    long SubmissionVersion
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-registered.v1";
}
