using ConferenceExample.EventStore;

namespace ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

/// <summary>
/// Conference BC: when and where a talk takes place.
/// </summary>
public record SubmissionScheduleChangedIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    long SubmissionVersion,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    string? RoomName
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-schedule-changed.v1";
}
