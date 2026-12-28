using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers;

/// <summary>
/// What the handlers of the Conference BC's answers to a submission have in common: move the
/// submission document to the new status. Not a handler itself — each message has its own.
///
/// The conference's stream version is stamped onto the document only for decisions, which can
/// follow one another (see <see cref="TalkSubmissionDocument.DecisionVersion"/>); the receipt and
/// the refusal can not.
/// </summary>
public class TalkSubmissionStatusUpdater(
    ITalkSubmissionDocumentRepository submissionRepository,
    TimeProvider timeProvider
)
{
    /// <param name="version">The version of the conference's stream the answer comes from.</param>
    /// <param name="submissionVersion">The submission the answer is about.</param>
    public async Task Apply(
        Guid talkId,
        Guid conferenceId,
        long version,
        SubmissionStatus status,
        long submissionVersion,
        string? reason = null,
        string? reasonCode = null,
        string? decisionReason = null
    )
    {
        var document = await submissionRepository.GetAnswered(
            talkId,
            conferenceId,
            submissionVersion
        );
        if (document is null)
            return;

        if (IsDecision(status))
        {
            // The organizer may change their mind (accept, reject or waitlist, in any order) until the
            // program is published, so a decision is not "forward" or "backward" by itself. It
            // applies when it is newer than the one the document reflects, which also keeps a
            // repeat or a late delivery of an older decision from undoing a newer one.
            if (version <= document.DecisionVersion)
                return;

            document.DecisionVersion = version;
            document.DecisionChangedAt = timeProvider.GetUtcNow();
        }
        else if (
            // Events are delivered at least once, and a late repeat of an earlier outcome must not
            // set the submission back (Accepted -> Submitted).
            Enum.TryParse<SubmissionStatus>(document.Status, out var current)
            && Stage(current) >= Stage(status)
        )
        {
            return;
        }

        document.Status = status.ToString();
        document.Reason = reason;
        document.ReasonCode = reasonCode;
        document.DecisionReason = decisionReason;

        await submissionRepository.Update(document);
    }

    private static bool IsDecision(SubmissionStatus status) =>
        status
            is SubmissionStatus.Accepted
                or SubmissionStatus.Rejected
                or SubmissionStatus.Waitlisted;

    // Pending, then either the conference's receipt or a refusal, then its decision.
    private static int Stage(SubmissionStatus status) =>
        status switch
        {
            SubmissionStatus.Pending => 0,
            SubmissionStatus.Submitted or SubmissionStatus.Failed => 1,
            _ => 2,
        };
}
