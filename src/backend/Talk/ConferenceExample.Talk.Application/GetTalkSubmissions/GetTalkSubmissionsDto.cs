namespace ConferenceExample.Talk.Application.GetTalkSubmissions;

public record GetTalkSubmissionsDto(
    Guid ConferenceId,
    string ConferenceName,
    Guid TalkTypeId,
    string Status,
    string? Reason,
    string? ReasonCode,
    DateTimeOffset SubmittedAt,
    string Title,
    string Abstract,
    IReadOnlyList<string> Tags,
    DateTimeOffset? SlotStart,
    DateTimeOffset? SlotEnd,
    string? RoomName,
    string? DecisionReason = null,
    bool HasNewDecision = false,
    bool HasNewSchedule = false,
    bool WithdrawalRequested = false,
    DateTimeOffset? WithdrawalRefusedAt = null
);
