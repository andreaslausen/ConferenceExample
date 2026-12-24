using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers;

/// <summary>
/// What the handlers of the Conference BC's answers to a submission have in common: move the
/// submission document to the new status. Not a handler itself — each event has its own.
///
/// All of these events are raised by the Conference BC, so <c>storedEvent.AggregateId</c> is the
/// ConferenceId and the talk is identified by the payload's TalkId. The Conference's stream
/// version is stamped onto the document only for decisions, which can follow one another (see
/// <see cref="TalkSubmissionDocument.DecisionVersion"/>); the receipt and the refusal can not.
/// </summary>
public class TalkSubmissionStatusUpdater(
    ITalkSubmissionDocumentRepository submissionRepository,
    TimeProvider timeProvider
)
{
    public async Task Apply(
        StoredEvent storedEvent,
        SubmissionStatus status,
        string? reason,
        string? reasonCode = null,
        string? decisionReason = null
    )
    {
        var payload = JsonSerializer.Deserialize<TalkReferencePayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var document = await submissionRepository.Get(payload.TalkId, storedEvent.AggregateId);
        if (document is null)
        {
            // The outcome belongs to another aggregate's stream than the Pending document it
            // updates, so it can overtake that document if creating it has to be retried. Failing
            // here retries this delivery too, instead of dropping the outcome for good.
            throw new InvalidOperationException(
                $"No submission of talk {payload.TalkId} to conference {storedEvent.AggregateId} has been projected yet."
            );
        }

        // The receipt and the refusal name the submission they answer; compare it with the one the
        // document shows. A withdrawn marker from before submissions were told apart has none, but
        // any later submission is newer than its withdrawal request.
        var projected = document.SubmissionVersion
            ?? (document.Withdrawn ? document.WithdrawalVersion : null);
        if (payload.SubmissionVersion > projected)
        {
            // The answer to a new submission overtook its Pending document: as above, try again.
            throw new InvalidOperationException(
                $"Submission {payload.SubmissionVersion} of talk {payload.TalkId} to conference {storedEvent.AggregateId} has not been projected yet."
            );
        }

        if (payload.SubmissionVersion < projected)
        {
            // About an earlier submission, which the speaker has taken back since.
            return;
        }

        if (document.Withdrawn)
        {
            // The speaker took the submission back; whatever the conference said before it heard
            // about that no longer matters.
            return;
        }

        if (IsDecision(status))
        {
            // The organizer may change their mind (accept, reject or waitlist, in any order) until the
            // program is published, so a decision is not "forward" or "backward" by itself. It
            // applies when it is newer than the one the document reflects, which also keeps a
            // repeat or a late delivery of an older decision from undoing a newer one.
            if (storedEvent.Version <= document.DecisionVersion)
                return;

            document.DecisionVersion = storedEvent.Version;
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

    // Decisions name only the talk. They cannot overtake a new submission: the receipt comes before
    // them on the conference's stream and holds them back until it is applied.
    private record TalkReferencePayload(Guid TalkId, long? SubmissionVersion = null);
}
