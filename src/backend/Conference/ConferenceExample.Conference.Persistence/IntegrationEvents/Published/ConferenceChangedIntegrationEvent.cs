using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// A conference was set up, or its name, status or submission deadline may have changed. Always the
/// current state as a whole, so a consumer needs no earlier message to make sense of it.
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
