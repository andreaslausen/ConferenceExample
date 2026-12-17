using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileCreated;

/// <summary>
/// Keeps the Conference BC's copy of the speaker's profile current, so a submission can be stamped with
/// who the speaker was at the moment it was registered.
/// </summary>
public class SpeakerProfileCreatedEventHandler(ISpeakerDocumentRepository repository)
    : ISpeakerProfileCreatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.Save(
            new SpeakerDocument
            {
                Id = storedEvent.AggregateId.ToString(),
                FirstName = payload.FirstName,
                LastName = payload.LastName,
                Biography = payload.Biography,
                Company = payload.Company,
                Links = SpeakerLinkList.From(payload.Website, payload.Links),
                Version = storedEvent.Version,
            }
        );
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
