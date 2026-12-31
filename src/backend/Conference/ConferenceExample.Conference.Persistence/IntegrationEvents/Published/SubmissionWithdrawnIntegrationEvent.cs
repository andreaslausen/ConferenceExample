using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// The conference gave a submission back; answers the withdrawal request <c>RequestId</c>.
/// </summary>
public record SubmissionWithdrawnIntegrationEvent(Guid ConferenceId, Guid TalkId, Guid RequestId)
    : IIntegrationEvent
{
    public static string EventType => "conference.submission-withdrawn.v1";
}
