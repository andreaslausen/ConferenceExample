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
/// version is deliberately not stamped onto the document: it belongs to another aggregate's
/// history.
/// </summary>
public class TalkSubmissionStatusUpdater(ITalkSubmissionDocumentRepository submissionRepository)
{
    public async Task Apply(StoredEvent storedEvent, SubmissionStatus status, string? reason)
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

        // Events are delivered at least once, and a late repeat of an earlier outcome must not
        // set the submission back (Accepted -> Submitted).
        if (
            Enum.TryParse<SubmissionStatus>(document.Status, out var current)
            && Stage(current) >= Stage(status)
        )
            return;

        document.Status = status.ToString();
        document.Reason = reason;

        await submissionRepository.Update(document);
    }

    // Pending, then either the conference's receipt or a refusal, then its decision.
    private static int Stage(SubmissionStatus status) =>
        status switch
        {
            SubmissionStatus.Pending => 0,
            SubmissionStatus.Submitted or SubmissionStatus.Failed => 1,
            _ => 2,
        };

    private record TalkReferencePayload(Guid TalkId);
}
