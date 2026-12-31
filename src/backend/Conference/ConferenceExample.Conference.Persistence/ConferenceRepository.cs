using System.Text.Json;
using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Persistence.IntegrationEvents;
using ConferenceExample.EventStore;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;
using GuidV7 = ConferenceExample.Conference.Domain.ValueObjects.Ids.GuidV7;

namespace ConferenceExample.Conference.Persistence;

public class ConferenceRepository(IConferenceEventStore eventStore) : IConferenceRepository
{
    private static readonly Dictionary<string, Type> EventTypeMap = new()
    {
        [nameof(ConferenceCreatedEvent)] = typeof(ConferenceCreatedEvent),
        [nameof(ConferenceRenamedEvent)] = typeof(ConferenceRenamedEvent),
        [nameof(ConferenceStatusChangedEvent)] = typeof(ConferenceStatusChangedEvent),
        [nameof(ConferenceDeletedEvent)] = typeof(ConferenceDeletedEvent),
        [nameof(ConferenceDetailsUpdatedEvent)] = typeof(ConferenceDetailsUpdatedEvent),
        [nameof(TalkSubmissionRegisteredEvent)] = typeof(TalkSubmissionRegisteredEvent),
        [nameof(TalkSubmissionRejectedEvent)] = typeof(TalkSubmissionRejectedEvent),
        [nameof(TalkSubmissionWithdrawnEvent)] = typeof(TalkSubmissionWithdrawnEvent),
        [nameof(TalkWithdrawalRefusedEvent)] = typeof(TalkWithdrawalRefusedEvent),
        [nameof(TalkAcceptedEvent)] = typeof(TalkAcceptedEvent),
        [nameof(TalkRejectedEvent)] = typeof(TalkRejectedEvent),
        [nameof(TalkWaitlistedEvent)] = typeof(TalkWaitlistedEvent),
        [nameof(TalkReviewedEvent)] = typeof(TalkReviewedEvent),
        [nameof(TalkScheduledEvent)] = typeof(TalkScheduledEvent),
        [nameof(TalkAssignedToRoomEvent)] = typeof(TalkAssignedToRoomEvent),
        [nameof(TalkUnscheduledEvent)] = typeof(TalkUnscheduledEvent),
        [nameof(TalkTypeDefinedEvent)] = typeof(TalkTypeDefinedEvent),
        [nameof(TalkTypeUpdatedEvent)] = typeof(TalkTypeUpdatedEvent),
        [nameof(TalkTypeRemovedEvent)] = typeof(TalkTypeRemovedEvent),
        [nameof(RoomAddedEvent)] = typeof(RoomAddedEvent),
        [nameof(RoomUpdatedEvent)] = typeof(RoomUpdatedEvent),
        [nameof(RoomRemovedEvent)] = typeof(RoomRemovedEvent),
        [nameof(TimeSlotAddedEvent)] = typeof(TimeSlotAddedEvent),
        [nameof(TimeSlotRemovedEvent)] = typeof(TimeSlotRemovedEvent),
    };

    public async Task<Result<ConferenceAggregate>> GetById(ConferenceId id)
    {
        var storedEvents = await eventStore.GetEvents(id.Value);

        if (storedEvents.Count == 0)
        {
            return Error.NotFound($"Conference with id {id.Value} not found.");
        }

        var domainEvents = storedEvents.Select(Deserialize).ToList();
        var conference = ConferenceAggregate.LoadFromHistory(domainEvents);

        // A deleted conference is gone as far as the rest of the system is concerned: nothing may
        // rename it, change it or register submissions for it any more.
        if (conference.IsDeleted)
        {
            return Error.NotFound($"Conference with id {id.Value} not found.");
        }

        return conference;
    }

    public async Task Save(ConferenceAggregate conference)
    {
        var uncommittedEvents = conference.GetUncommittedEvents();

        if (uncommittedEvents.Count == 0)
        {
            return;
        }

        var storedEvents = uncommittedEvents
            .Select(
                (e, i) =>
                    new StoredEvent(
                        GuidV7.NewGuid(),
                        e.AggregateId,
                        e.GetType().Name,
                        JsonSerializer.Serialize(e, e.GetType()),
                        e.OccurredAt,
                        conference.Version + i + 1
                    )
            )
            .ToList();

        await eventStore.AppendEvents(
            uncommittedEvents[0].AggregateId,
            storedEvents,
            conference.Version,
            ConferenceIntegrationEventTranslator.Translate(
                conference,
                uncommittedEvents,
                conference.Version
            )
        );

        conference.ClearUncommittedEvents();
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
