using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: the organizer's decision on a talk.
/// </summary>
public record SubmissionDecidedIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    string Decision,
    string? Reason
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-decided.v1";
}
