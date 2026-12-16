using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Persistence.Projections;

namespace ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileCreated;

public class SpeakerProfileCreatedEventHandler(ISpeakerDocumentRepository documentRepository)
    : ISpeakerProfileCreatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var newDocument = new SpeakerDocument
        {
            Id = storedEvent.AggregateId.ToString(),
            UserId = payload.UserId.ToString(),
            FirstName = payload.FirstName,
            LastName = payload.LastName,
            Biography = payload.Biography,
            CreatedAt = storedEvent.OccurredAt,
            LastModifiedAt = storedEvent.OccurredAt,
            Version = storedEvent.Version,
        };

        await documentRepository.Save(newDocument);
    }

    private record Payload(Guid UserId, string FirstName, string LastName, string Biography);
}
