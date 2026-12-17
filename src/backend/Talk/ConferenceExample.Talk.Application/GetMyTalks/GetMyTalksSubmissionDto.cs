namespace ConferenceExample.Talk.Application.GetMyTalks;

/// <summary>
/// What became of one submission of a talk, as far as the list of talks needs it. The full
/// history, including the content that was submitted, is <c>GetTalkSubmissions</c>. The two flags say
/// whether the decision or the schedule changed since the speaker last looked at the talk.
/// </summary>
public record GetMyTalksSubmissionDto(
    Guid ConferenceId,
    string ConferenceName,
    string Status,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    string? RoomName,
    bool HasNewDecision = false,
    bool HasNewSchedule = false
);
