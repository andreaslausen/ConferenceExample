using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Persistence.IntegrationEvents;

namespace ConferenceExample.Talk.Persistence;

public class TalkRepository(ITalkEventStore eventStore) : ITalkRepository
{
    private static readonly Dictionary<string, Type> EventTypeMap = new()
    {
        [nameof(TalkCreatedEvent)] = typeof(TalkCreatedEvent),
        [nameof(TalkTitleEditedEvent)] = typeof(TalkTitleEditedEvent),
        [nameof(TalkAbstractEditedEvent)] = typeof(TalkAbstractEditedEvent),
        [nameof(TalkTagAddedEvent)] = typeof(TalkTagAddedEvent),
        [nameof(TalkTagRemovedEvent)] = typeof(TalkTagRemovedEvent),
        [nameof(CoSpeakerAddedEvent)] = typeof(CoSpeakerAddedEvent),
        [nameof(CoSpeakerInvitedEvent)] = typeof(CoSpeakerInvitedEvent),
        [nameof(CoSpeakerInvitationDeclinedEvent)] = typeof(CoSpeakerInvitationDeclinedEvent),
        [nameof(CoSpeakerInvitationWithdrawnEvent)] = typeof(CoSpeakerInvitationWithdrawnEvent),
        [nameof(TalkDetailsEditedEvent)] = typeof(TalkDetailsEditedEvent),
        [nameof(CoSpeakerRemovedEvent)] = typeof(CoSpeakerRemovedEvent),
        [nameof(TalkDeletedEvent)] = typeof(TalkDeletedEvent),
        [nameof(TalkSubmittedToConferenceEvent)] = typeof(TalkSubmittedToConferenceEvent),
        [nameof(TalkWithdrawalRequestedEvent)] = typeof(TalkWithdrawalRequestedEvent),
        [nameof(TalkSubmissionKeptEvent)] = typeof(TalkSubmissionKeptEvent),
        [nameof(TalkWithdrawnFromConferenceEvent)] = typeof(TalkWithdrawnFromConferenceEvent),
        [nameof(TalkSeenBySpeakerEvent)] = typeof(TalkSeenBySpeakerEvent),
    };

    public async Task<Result<Domain.TalkManagement.Talk>> GetById(TalkId id)
    {
        var storedEvents = await eventStore.GetEvents(id.Value);

        if (storedEvents.Count == 0)
        {
            return Error.NotFound($"Talk with id {id.Value} not found.");
        }

        var domainEvents = storedEvents.Select(Deserialize).ToList();
        return Domain.TalkManagement.Talk.LoadFromHistory(domainEvents);
    }

    public async Task Save(Domain.TalkManagement.Talk talk)
    {
        var uncommittedEvents = talk.GetUncommittedEvents();

        if (uncommittedEvents.Count == 0)
        {
            return;
        }

        var storedEvents = uncommittedEvents
            .Select(
                (e, i) =>
                    new StoredEvent(
                        GuidV7.NewGuid().Value,
                        e.AggregateId,
                        e.GetType().Name,
                        JsonSerializer.Serialize(e, e.GetType()),
                        e.OccurredAt,
                        talk.Version + i + 1
                    )
            )
            .ToList();

        await eventStore.AppendEvents(
            uncommittedEvents[0].AggregateId,
            storedEvents,
            talk.Version,
            TalkIntegrationEventTranslator.Translate(uncommittedEvents, talk.Version)
        );

        talk.ClearUncommittedEvents();
    }

    private static IDomainEvent Deserialize(StoredEvent storedEvent)
    {
        if (!EventTypeMap.TryGetValue(storedEvent.EventType, out var type))
        {
            throw new InvalidOperationException($"Unknown event type: {storedEvent.EventType}");
        }

        return (IDomainEvent)(
            JsonSerializer.Deserialize(storedEvent.Payload, type)
            ?? throw new InvalidOperationException(
                $"Failed to deserialize event: {storedEvent.EventType}"
            )
        );
    }
}
