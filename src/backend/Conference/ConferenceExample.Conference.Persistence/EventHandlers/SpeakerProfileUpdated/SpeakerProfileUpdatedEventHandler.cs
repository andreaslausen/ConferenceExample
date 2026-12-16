using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileUpdated;

/// <summary>
/// Keeps the Conference BC's copy of the speaker's profile current, so a submission can be stamped with
/// who the speaker was at the moment it was registered.
/// </summary>
public class SpeakerProfileUpdatedEventHandler(ISpeakerDocumentRepository repository)
    : ISpeakerProfileUpdatedEventHandler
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
                Version = storedEvent.Version,
            }
        );
    }

    private record Payload(string FirstName, string LastName, string Biography);
}
