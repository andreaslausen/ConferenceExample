using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// When and where a talk takes place may have changed. Always slot and room as they are now; all
/// empty once the talk is out of the schedule.
/// </summary>
public record SubmissionScheduleChangedIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    string? RoomName
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-schedule-changed.v1";
}
