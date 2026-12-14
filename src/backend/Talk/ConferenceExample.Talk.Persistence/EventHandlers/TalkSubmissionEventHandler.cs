using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers;

/// <summary>
/// Projects the outcome of a submission back to the speaker. All four events are raised by the
/// Conference BC, so <c>storedEvent.AggregateId</c> is the ConferenceId and the talk is identified
/// by the payload's TalkId. The Conference's stream version is deliberately not stamped onto the
/// document: it belongs to another aggregate's history.
/// </summary>
public class TalkSubmissionEventHandler(ITalkSubmissionDocumentRepository submissionRepository)
{
    public Task HandleSubmissionRegistered(StoredEvent storedEvent) =>
        ApplyStatus(storedEvent, SubmissionStatus.Submitted, reason: null);

    public Task HandleTalkAccepted(StoredEvent storedEvent) =>
        ApplyStatus(storedEvent, SubmissionStatus.Accepted, reason: null);

    public Task HandleTalkRejected(StoredEvent storedEvent) =>
        ApplyStatus(storedEvent, SubmissionStatus.Rejected, reason: null);

    public async Task HandleSubmissionRejected(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<SubmissionRejectedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        await ApplyStatus(storedEvent, SubmissionStatus.Failed, payload.Reason);
    }

    private async Task ApplyStatus(StoredEvent storedEvent, SubmissionStatus status, string? reason)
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

    private record SubmissionRejectedPayload(Guid TalkId, string Reason);
}
