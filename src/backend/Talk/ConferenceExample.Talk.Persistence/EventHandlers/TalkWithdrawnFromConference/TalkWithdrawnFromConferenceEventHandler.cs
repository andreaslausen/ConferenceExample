using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawnFromConference;

/// <summary>
/// Takes the submission off the speaker's list. The document stays behind as a withdrawn marker (see
/// <see cref="TalkSubmissionDocument.Withdrawn"/>), so a decision of the conference that is still
/// on its way is dropped instead of retried.
/// </summary>
public class TalkWithdrawnFromConferenceEventHandler(
    ITalkDocumentRepository readModelRepository,
    ITalkSubmissionDocumentRepository submissionRepository
) : ITalkWithdrawnFromConferenceEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var submission = await submissionRepository.Get(
            storedEvent.AggregateId,
            payload.ConferenceId
        );
        if (
            submission is null
            || submission.Withdrawn
            || submission.WithdrawalVersion >= storedEvent.Version
        )
        {
            // Not there (the talk was never projected), already handled, or submitted again since:
            // this is a repeat.
            return;
        }

        submission.Withdrawn = true;
        await submissionRepository.Update(submission);

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.SubmissionCount = Math.Max(0, readModel.SubmissionCount - 1);
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid ConferenceId);
}
