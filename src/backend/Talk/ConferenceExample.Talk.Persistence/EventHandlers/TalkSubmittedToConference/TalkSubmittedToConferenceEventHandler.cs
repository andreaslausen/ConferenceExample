using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmittedToConference;

/// <summary>
/// Records the submission as Pending. It becomes Submitted, Accepted, Rejected or Failed once
/// the Conference BC reports back — see <see cref="TalkSubmissionStatusUpdater"/>.
/// </summary>
public class TalkSubmittedToConferenceEventHandler(
    ITalkDocumentRepository readModelRepository,
    ITalkSubmissionDocumentRepository submissionRepository
) : ITalkSubmittedToConferenceEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await submissionRepository.Save(
            new TalkSubmissionDocument
            {
                Id = TalkSubmissionDocument.BuildId(storedEvent.AggregateId, payload.ConferenceId),
                TalkId = storedEvent.AggregateId.ToString(),
                ConferenceId = payload.ConferenceId.ToString(),
                TalkTypeId = payload.TalkTypeId.ToString(),
                SpeakerId = payload.SpeakerId.ToString(),
                Status = SubmissionStatus.Pending.ToString(),
                SubmittedAt = storedEvent.OccurredAt,
                Title = payload.Title,
                Abstract = payload.Abstract,
                Tags = payload.Tags,
            }
        );

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.SubmissionCount++;
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(
        Guid ConferenceId,
        Guid TalkTypeId,
        Guid SpeakerId,
        string Title,
        string Abstract,
        List<string> Tags
    );
}
