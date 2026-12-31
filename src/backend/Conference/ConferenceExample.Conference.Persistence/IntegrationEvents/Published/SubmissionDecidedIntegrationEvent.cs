using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.IntegrationEvents.Published;

/// <summary>
/// The organizer accepted, rejected or waitlisted a talk (<c>Decision</c>: <c>Accepted</c>,
/// <c>Rejected</c> or <c>Waitlisted</c>). <c>Reason</c> is the organizer's, for a rejection only.
/// <c>SubmissionVersion</c> names the submission that was decided on.
/// </summary>
public record SubmissionDecidedIntegrationEvent(
    Guid ConferenceId,
    Guid TalkId,
    long SubmissionVersion,
    string Decision,
    string? Reason
) : IIntegrationEvent
{
    public static string EventType => "conference.submission-decided.v1";
}
