using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationDeclined;

/// <summary>
/// The invited speaker turned the invitation down: it is no longer pending.
/// </summary>
public class CoSpeakerInvitationDeclinedEventHandler(ITalkDocumentRepository readModelRepository)
    : ICoSpeakerInvitationDeclinedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.InvitedSpeakerIds.RemoveAll(id => id == payload.CoSpeakerId.ToString());

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private record Payload(Guid CoSpeakerId);
}
