using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Persistence.Projections;

namespace ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileUpdated;

public class SpeakerProfileUpdatedEventHandler(ISpeakerDocumentRepository documentRepository)
    : ISpeakerProfileUpdatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var existingDocument = await documentRepository.GetById(storedEvent.AggregateId);
        if (existingDocument is null)
            return;

        existingDocument.FirstName = payload.FirstName;
        existingDocument.LastName = payload.LastName;
        existingDocument.Biography = payload.Biography;
        existingDocument.Company = payload.Company;
        existingDocument.Website = payload.Website;
        existingDocument.Links = payload.Links ?? [];
        existingDocument.LastModifiedAt = storedEvent.OccurredAt;
        existingDocument.Version = storedEvent.Version;

        await documentRepository.Update(existingDocument);
    }

    // Company, website and links are missing from events stored before they existed.
    private record Payload(
        string FirstName,
        string LastName,
        string Biography,
        string? Company = null,
        string? Website = null,
        List<string>? Links = null
    );
}
