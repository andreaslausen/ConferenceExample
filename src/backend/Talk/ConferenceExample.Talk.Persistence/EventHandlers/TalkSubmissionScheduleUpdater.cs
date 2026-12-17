using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers;

/// <summary>
/// What the handlers of the Conference BC's scheduling events have in common: write the talk's
/// time or room onto the submission document the speaker reads. Not a handler itself — each
/// event has its own.
///
/// Both events are raised by the Conference BC, so <c>storedEvent.AggregateId</c> is the
/// ConferenceId and the talk is identified by the payload's TalkId. The Conference stream's
/// version is kept in <see cref="TalkSubmissionDocument.ScheduleVersion"/>, separate from the
/// submission's status, so an event that is delivered again — or late — does not undo a newer
/// scheduling.
/// </summary>
public class TalkSubmissionScheduleUpdater(
    ITalkSubmissionDocumentRepository submissionRepository,
    TimeProvider timeProvider
)
{
    public async Task Apply(StoredEvent storedEvent, Action<TalkSubmissionDocument> schedule)
    {
        var payload = JsonSerializer.Deserialize<TalkReferencePayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var document = await submissionRepository.Get(payload.TalkId, storedEvent.AggregateId);
        if (document is null)
        {
            // The talk can only be scheduled after its submission was registered, so the
            // document is merely late. Failing retries this delivery instead of dropping it.
            throw new InvalidOperationException(
                $"No submission of talk {payload.TalkId} to conference {storedEvent.AggregateId} has been projected yet."
            );
        }

        if (document.Withdrawn || document.ScheduleVersion >= storedEvent.Version)
            return;

        schedule(document);
        document.ScheduleVersion = storedEvent.Version;
        document.ScheduleChangedAt = timeProvider.GetUtcNow();

        await submissionRepository.Update(document);
    }

    private record TalkReferencePayload(Guid TalkId);
}
