using System.Text.Json;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers;

/// <summary>
/// What the handlers of the conference's own talk events (accepted, rejected, scheduled, assigned
/// to a room) have in common: find the talk's document and apply one change to it. Not a handler
/// itself — each event has its own.
///
/// All of these events are raised on the conference's stream, so the aggregate id identifies the
/// conference and the payload names the talk within it.
/// </summary>
public class ConferenceTalkDocumentUpdater(
    IConferenceTalkDocumentRepository readModelRepository,
    IConferenceRepository conferenceRepository
)
{
    public async Task Apply(StoredEvent storedEvent, Action<ConferenceTalkDocument> apply)
    {
        var payload = JsonSerializer.Deserialize<TalkIdPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.Get(storedEvent.AggregateId, payload.TalkId);
        if (readModel is null)
        {
            // A talk the speaker has withdrawn since is no longer part of the conference, and its
            // document is gone with it: there is nothing left to update.
            if (!await IsPartOfConference(storedEvent.AggregateId, payload.TalkId))
                return;

            // The talk's document is written when its submission is registered, from an event on
            // the talk's own stream. If that has to be retried, this conference-side event can
            // overtake it; failing here retries this delivery too, instead of dropping the update.
            throw new InvalidOperationException(
                $"Talk {payload.TalkId} of conference {storedEvent.AggregateId} has not been projected yet."
            );
        }

        apply(readModel);
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
    }

    private async Task<bool> IsPartOfConference(Guid conferenceId, Guid talkId)
    {
        var conference = await conferenceRepository.GetById(
            new ConferenceId(new GuidV7(conferenceId))
        );

        return conference.IsSuccess
            && conference.Value.Talks.Any(t => t.Id == new TalkId(new GuidV7(talkId)));
    }

    private record TalkIdPayload(Guid TalkId);
}
