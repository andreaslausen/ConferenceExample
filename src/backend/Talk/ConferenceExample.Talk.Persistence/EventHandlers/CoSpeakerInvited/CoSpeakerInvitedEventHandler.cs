using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvited;

/// <summary>
/// Lists the speaker as invited, so the invitation shows up for them. They are not a co-speaker yet.
/// </summary>
public class CoSpeakerInvitedEventHandler(ITalkDocumentRepository readModelRepository)
    : ICoSpeakerInvitedEventHandler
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
        if (!readModel.InvitedSpeakerIds.Contains(coSpeakerId))
        {
            readModel.InvitedSpeakerIds.Add(coSpeakerId);
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid CoSpeakerId);
}
