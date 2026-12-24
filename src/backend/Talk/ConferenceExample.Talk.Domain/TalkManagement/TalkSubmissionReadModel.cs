namespace ConferenceExample.Talk.Domain.TalkManagement;

public record TalkSubmissionReadModel(
    Guid TalkId,
    Guid ConferenceId,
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
    DateTimeOffset? DecisionChangedAt = null,
    DateTimeOffset? ScheduleChangedAt = null,
    bool WithdrawalRequested = false,
    DateTimeOffset? WithdrawalRefusedAt = null
);
