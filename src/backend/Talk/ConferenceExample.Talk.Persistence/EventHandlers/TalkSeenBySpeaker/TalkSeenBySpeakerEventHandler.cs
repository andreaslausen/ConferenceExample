using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkSeenBySpeaker;

public class TalkSeenBySpeakerEventHandler(ITalkSeenDocumentRepository seenRepository)
    : ITalkSeenBySpeakerEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var document = new TalkSeenDocument
        {
            Id = TalkSeenDocument.BuildId(payload.SpeakerId, storedEvent.AggregateId),
            SpeakerId = payload.SpeakerId.ToString(),
            TalkId = storedEvent.AggregateId.ToString(),
            SeenAt = storedEvent.OccurredAt,
            Version = storedEvent.Version,
        };

        // The first look creates the document, every later one moves it forward.
        await seenRepository.Save(document);
        await seenRepository.Update(document);
    }

    private record Payload(Guid SpeakerId);
}
