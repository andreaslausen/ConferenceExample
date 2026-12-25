using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: a conference's name, status and submission deadline.
/// </summary>
public record ConferenceChangedIntegrationEvent(
    Guid ConferenceId,
    string Name,
    string Status,
    DateTimeOffset? SubmissionDeadline
) : IIntegrationEvent
{
    public static string EventType => "conference.conference-changed.v1";
}
