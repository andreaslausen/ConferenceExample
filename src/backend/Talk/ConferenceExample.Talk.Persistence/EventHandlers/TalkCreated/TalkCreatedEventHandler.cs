using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkCreated;

public class TalkCreatedEventHandler(ITalkDocumentRepository readModelRepository)
    : ITalkCreatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var newReadModel = new TalkDocument
        {
            Id = storedEvent.AggregateId.ToString(),
            Title = payload.Title,
            Abstract = payload.Abstract,
            SpeakerId = payload.SpeakerId.ToString(),
            Tags = payload.Tags,
            SubmissionCount = 0,
            CreatedAt = storedEvent.OccurredAt,
            LastModifiedAt = storedEvent.OccurredAt,
            Version = storedEvent.Version,
        };

        await readModelRepository.Save(newReadModel);
    }

    private record Payload(string Title, string Abstract, Guid SpeakerId, List<string> Tags);
}
