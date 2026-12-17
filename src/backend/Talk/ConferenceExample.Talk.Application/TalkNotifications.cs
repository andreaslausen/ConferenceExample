namespace ConferenceExample.Talk.Application;

/// <summary>
/// What counts as new to a speaker: a decision or a change of the schedule that reached the Talk
/// BC after the speaker last looked at the talk. A speaker who has never looked at the talk gets
/// everything that changed; a submission that never changed has nothing to report.
/// </summary>
internal static class TalkNotifications
{
    public static bool IsNew(DateTimeOffset? changedAt, DateTimeOffset? seenAt) =>
        changedAt is not null && (seenAt is null || changedAt > seenAt);
}
