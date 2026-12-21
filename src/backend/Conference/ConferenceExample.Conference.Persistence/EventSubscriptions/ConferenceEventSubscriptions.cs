using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceCreated;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDeleted;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDetailsUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceRenamed;
using ConferenceExample.Conference.Persistence.EventHandlers.ConferenceStatusChanged;
using ConferenceExample.Conference.Persistence.EventHandlers.RoomAdded;
using ConferenceExample.Conference.Persistence.EventHandlers.RoomRemoved;
using ConferenceExample.Conference.Persistence.EventHandlers.RoomUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileCreated;
using ConferenceExample.Conference.Persistence.EventHandlers.SpeakerProfileUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkAccepted;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkAssignedToRoom;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkRejected;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkReviewed;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkScheduled;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkSubmittedToConference;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeDefined;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeRemoved;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkTypeUpdated;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkUnscheduled;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkWaitlisted;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawalRequested;
using ConferenceExample.Conference.Persistence.EventHandlers.TalkWithdrawnFromConference;
using ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotAdded;
using ConferenceExample.Conference.Persistence.EventHandlers.TimeSlotRemoved;
using ConferenceExample.EventStore;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Conference.Persistence.EventSubscriptions;

/// <summary>
/// Wires Conference BC read-model handlers to the in-memory event bus.
/// Each event is dispatched to its own handler.
/// </summary>
public static class ConferenceEventSubscriptions
{
    // Talk BC's and Speaker BC's event classes live in Talk.Domain/Speaker.Domain, which
    // Conference.Persistence must not reference (bounded context isolation, enforced by
    // ConferenceDependencyRules). These constants mirror the external event class names so the
    // subscription below is at least a named constant rather than an inline magic string.
    private const string TalkSubmittedToConferenceEventType = "TalkSubmittedToConferenceEvent";
    private const string TalkWithdrawalRequestedEventType = "TalkWithdrawalRequestedEvent";
    private const string TalkWithdrawnFromConferenceEventType = "TalkWithdrawnFromConferenceEvent";
    private const string SpeakerProfileCreatedEventType = "SpeakerProfileCreatedEvent";
    private const string SpeakerProfileUpdatedEventType = "SpeakerProfileUpdatedEvent";

    public static void Subscribe(IEventBus eventBus, IServiceScopeFactory scopeFactory)
    {
        SubscribeHandler<IConferenceCreatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(ConferenceCreatedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IConferenceRenamedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(ConferenceRenamedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IConferenceStatusChangedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(ConferenceStatusChangedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IConferenceDeletedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(ConferenceDeletedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IConferenceDetailsUpdatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(ConferenceDetailsUpdatedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkTypeDefinedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkTypeDefinedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkTypeUpdatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkTypeUpdatedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkTypeRemovedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkTypeRemovedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IRoomAddedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(RoomAddedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IRoomUpdatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(RoomUpdatedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IRoomRemovedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(RoomRemovedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITimeSlotAddedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TimeSlotAddedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITimeSlotRemovedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TimeSlotRemovedEvent),
            (h, e) => h.Handle(e)
        );

        // Talk BC: a speaker submits one of their talks here. Their later edits are deliberately
        // not subscribed to — a registered submission keeps the content it was submitted with.
        SubscribeHandler<ITalkSubmittedToConferenceEventHandler>(
            eventBus,
            scopeFactory,
            TalkSubmittedToConferenceEventType,
            (h, e) => h.Handle(e)
        );

        // Talk BC: a speaker asks for a submission back, which the conference answers
        SubscribeHandler<ITalkWithdrawalRequestedEventHandler>(
            eventBus,
            scopeFactory,
            TalkWithdrawalRequestedEventType,
            (h, e) => h.Handle(e)
        );
        // ... and withdrawals from before they needed that answer
        SubscribeHandler<ITalkWithdrawnFromConferenceEventHandler>(
            eventBus,
            scopeFactory,
            TalkWithdrawnFromConferenceEventType,
            (h, e) => h.Handle(e)
        );

        // Speaker BC: profile details, snapshotted into a submission when it is registered
        SubscribeHandler<ISpeakerProfileCreatedEventHandler>(
            eventBus,
            scopeFactory,
            SpeakerProfileCreatedEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ISpeakerProfileUpdatedEventHandler>(
            eventBus,
            scopeFactory,
            SpeakerProfileUpdatedEventType,
            (h, e) => h.Handle(e)
        );

        // The conference's own decisions about a submission
        SubscribeHandler<ITalkAcceptedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkAcceptedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkRejectedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkRejectedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkWaitlistedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkWaitlistedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkReviewedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkReviewedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkScheduledEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkScheduledEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkAssignedToRoomEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkAssignedToRoomEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkUnscheduledEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkUnscheduledEvent),
            (h, e) => h.Handle(e)
        );
    }

    private static void SubscribeHandler<THandler>(
        IEventBus eventBus,
        IServiceScopeFactory scopeFactory,
        string eventType,
        Func<THandler, StoredEvent, Task> dispatch
    )
        where THandler : notnull
    {
        eventBus.Subscribe(eventType, async storedEvent =>
        {
            using var scope = scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<THandler>();
            await dispatch(handler, storedEvent);
        });
    }
}
