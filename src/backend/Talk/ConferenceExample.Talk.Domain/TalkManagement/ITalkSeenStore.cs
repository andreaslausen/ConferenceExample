using ConferenceExample.Talk.Domain.SpeakerManagement;

namespace ConferenceExample.Talk.Domain.TalkManagement;

/// <summary>
/// Remembers when a speaker last looked at a talk, so that the conference's answers that came in
/// since can be reported as new. It is the write side of <see cref="ITalkSeenReadModelRepository"/>.
/// This is a speaker's own bookkeeping, not something that happened in the domain, so it is not
/// event sourced and there is no aggregate for it; it is deliberately not named
/// <c>*ReadModelRepository</c> because a command handler writes to it (see <c>ISpeakerReplica</c>).
/// </summary>
public interface ITalkSeenStore
{
    /// <summary>
    /// Records that <paramref name="speakerId"/> has seen the talks as of <paramref name="seenAt"/>.
    /// </summary>
    Task MarkSeen(SpeakerId speakerId, IReadOnlyCollection<TalkId> talkIds, DateTimeOffset seenAt);
}
