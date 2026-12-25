using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// The conference took a submitted talk into review. <c>SubmissionVersion</c> names the submission
/// it answers.
/// </summary>
public record SubmissionRegisteredIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    long SubmissionVersion
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-registered.v1";
}
