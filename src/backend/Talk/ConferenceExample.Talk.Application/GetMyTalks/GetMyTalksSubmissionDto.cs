namespace ConferenceExample.Talk.Application.GetMyTalks;

/// <summary>
/// What became of one submission of a talk, as far as the list of talks needs it. The full
/// history, including the content that was submitted, is <c>GetTalkSubmissions</c>.
/// </summary>
public record GetMyTalksSubmissionDto(
    Guid ConferenceId,
    string ConferenceName,
    string Status,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    string? RoomName
);
