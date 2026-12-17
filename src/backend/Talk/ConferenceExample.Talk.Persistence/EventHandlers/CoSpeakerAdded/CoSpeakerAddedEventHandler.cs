using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerAdded;

public class CoSpeakerAddedEventHandler(ITalkDocumentRepository readModelRepository)
    : ICoSpeakerAddedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var coSpeakerId = payload.CoSpeakerId.ToString();
        if (!readModel.CoSpeakerIds.Contains(coSpeakerId))
        {
            readModel.CoSpeakerIds.Add(coSpeakerId);
        }
        // An accepted invitation: the speaker is a co-speaker now, no longer merely invited.
        readModel.InvitedSpeakerIds.RemoveAll(id => id == coSpeakerId);
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid CoSpeakerId);
}
