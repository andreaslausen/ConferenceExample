namespace ConferenceExample.Talk.Domain.ConferenceManagement;

/// <summary>
/// Whether a conference has moved past its call for speakers, replicated from the Conference BC's
/// status changes and its submission deadline. It lets the Talk BC turn a submission away right away instead of letting the
/// speaker find out from a late "not possible" status.
///
/// It is a hint, not the decision: the conference remains the authority and still rejects what it
/// does not accept (see <c>Conference.SubmitTalk</c>). That is why it only answers "known to be
/// past it" — a conference the Talk BC has not heard of yet, or one that is still being prepared,
/// is left to the conference to judge, so a replica that lags a moment behind never refuses a valid
/// submission. Deliberately not named <c>*ReadModelRepository</c> (see <c>ISpeakerReplica</c>).
/// </summary>
public interface ISubmissionWindowReplica
{
    /// <summary>
    /// Whether the conference is known to be closed for submissions at <paramref name="now"/>: its
    /// call for speakers has ended, its program is already published, or its submission deadline
    /// has passed.
    /// </summary>
    Task<bool> IsClosedForSubmissions(ConferenceId conferenceId, DateTimeOffset now);
}
