using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: it gave a submission back.
/// </summary>
public record SubmissionWithdrawnIntegrationEvent(Guid ConferenceId, Guid TalkId, Guid RequestId)
    : IIntegrationEvent
{
    public static string EventType => "conference.submission-withdrawn.v1";
}
