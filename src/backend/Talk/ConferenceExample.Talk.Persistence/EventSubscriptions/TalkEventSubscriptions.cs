using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceDetailsUpdated;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceRenamed;
using ConferenceExample.Talk.Persistence.EventHandlers.ConferenceStatusChanged;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerAdded;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationDeclined;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationWithdrawn;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvited;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerRemoved;
using ConferenceExample.Talk.Persistence.EventHandlers.SpeakerProfileCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAbstractEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAccepted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAssignedToRoom;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkDeleted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkDetailsEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkRejected;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkScheduled;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSeenBySpeaker;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionKept;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRegistered;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionRejected;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionWithdrawn;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmittedToConference;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTagAdded;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTagRemoved;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTitleEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkUnscheduled;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWaitlisted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRefused;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRequested;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawnFromConference;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Talk.Persistence.EventSubscriptions;

/// <summary>
/// Wires Talk BC read-model handlers to the in-memory event bus. Each event is dispatched to its
/// own handler.
///
/// Besides its own events, the Talk BC listens to two other contexts:
/// the Speaker BC, to learn which speaker profile belongs to which account, and the Conference BC,
/// to learn what became of a submission (registered, accepted, rejected, put on the waiting list, refused outright,
/// or given back on request),
/// when and where an accepted talk takes place, and which status the conference is in.
/// It keeps no other copy of their state. The answers to a withdrawal request are the one case where a
/// Conference BC event changes the talk itself instead of a projection.
/// </summary>
public static class TalkEventSubscriptions
{
    // Conference BC's and Speaker BC's event classes live in Conference.Domain/Speaker.Domain,
    // which Talk.Persistence must not reference (bounded context isolation, enforced by
    // TalkDependencyRules). These constants mirror the external event class names so the
    // subscriptions below are at least named constants rather than inline magic strings.
    private const string TalkSubmissionRegisteredEventType = "TalkSubmissionRegisteredEvent";
    private const string TalkSubmissionRejectedEventType = "TalkSubmissionRejectedEvent";
    private const string TalkSubmissionWithdrawnEventType = "TalkSubmissionWithdrawnEvent";
    private const string TalkWithdrawalRefusedEventType = "TalkWithdrawalRefusedEvent";
    private const string TalkAcceptedEventType = "TalkAcceptedEvent";
    private const string TalkRejectedEventType = "TalkRejectedEvent";
    private const string TalkWaitlistedEventType = "TalkWaitlistedEvent";
    private const string TalkScheduledEventType = "TalkScheduledEvent";
    private const string TalkAssignedToRoomEventType = "TalkAssignedToRoomEvent";
    private const string TalkUnscheduledEventType = "TalkUnscheduledEvent";
    private const string SpeakerProfileCreatedEventType = "SpeakerProfileCreatedEvent";
    private const string ConferenceCreatedEventType = "ConferenceCreatedEvent";
    private const string ConferenceRenamedEventType = "ConferenceRenamedEvent";
    private const string ConferenceDetailsUpdatedEventType = "ConferenceDetailsUpdatedEvent";
    private const string ConferenceStatusChangedEventType = "ConferenceStatusChangedEvent";

    public static void Subscribe(IEventBus eventBus, IServiceScopeFactory scopeFactory)
    {
        // Talk's own events
        SubscribeHandler<ITalkCreatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkCreatedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkTitleEditedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkTitleEditedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkAbstractEditedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkAbstractEditedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkDetailsEditedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkDetailsEditedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkTagAddedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkTagAddedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkTagRemovedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkTagRemovedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ICoSpeakerAddedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(CoSpeakerAddedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ICoSpeakerInvitedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(CoSpeakerInvitedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ICoSpeakerInvitationDeclinedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(CoSpeakerInvitationDeclinedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ICoSpeakerInvitationWithdrawnEventHandler>(
            eventBus,
            scopeFactory,
            nameof(CoSpeakerInvitationWithdrawnEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ICoSpeakerRemovedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(CoSpeakerRemovedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkDeletedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkDeletedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkSubmittedToConferenceEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkSubmittedToConferenceEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkWithdrawalRequestedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkWithdrawalRequestedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkSubmissionKeptEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkSubmissionKeptEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkWithdrawnFromConferenceEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkWithdrawnFromConferenceEvent),
            (h, e) => h.Handle(e)
        );

        SubscribeHandler<ITalkSeenBySpeakerEventHandler>(
            eventBus,
            scopeFactory,
            nameof(TalkSeenBySpeakerEvent),
            (h, e) => h.Handle(e)
        );

        // Conference BC: what became of a submission
        SubscribeHandler<ITalkSubmissionRegisteredEventHandler>(
            eventBus,
            scopeFactory,
            TalkSubmissionRegisteredEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkSubmissionRejectedEventHandler>(
            eventBus,
            scopeFactory,
            TalkSubmissionRejectedEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkAcceptedEventHandler>(
            eventBus,
            scopeFactory,
            TalkAcceptedEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkRejectedEventHandler>(
            eventBus,
            scopeFactory,
            TalkRejectedEventType,
            (h, e) => h.Handle(e)
        );

        SubscribeHandler<ITalkWaitlistedEventHandler>(
            eventBus,
            scopeFactory,
            TalkWaitlistedEventType,
            (h, e) => h.Handle(e)
        );

        // Conference BC: the answer to a withdrawal request
        SubscribeHandler<ITalkSubmissionWithdrawnEventHandler>(
            eventBus,
            scopeFactory,
            TalkSubmissionWithdrawnEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkWithdrawalRefusedEventHandler>(
            eventBus,
            scopeFactory,
            TalkWithdrawalRefusedEventType,
            (h, e) => h.Handle(e)
        );

        // Conference BC: when and where the talk takes place
        SubscribeHandler<ITalkScheduledEventHandler>(
            eventBus,
            scopeFactory,
            TalkScheduledEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkAssignedToRoomEventHandler>(
            eventBus,
            scopeFactory,
            TalkAssignedToRoomEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ITalkUnscheduledEventHandler>(
            eventBus,
            scopeFactory,
            TalkUnscheduledEventType,
            (h, e) => h.Handle(e)
        );

        // Speaker BC: which profile belongs to which account
        SubscribeHandler<ISpeakerProfileCreatedEventHandler>(
            eventBus,
            scopeFactory,
            SpeakerProfileCreatedEventType,
            (h, e) => h.Handle(e)
        );

        // Conference BC: names for the speaker's submission list
        SubscribeHandler<IConferenceCreatedEventHandler>(
            eventBus,
            scopeFactory,
            ConferenceCreatedEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IConferenceRenamedEventHandler>(
            eventBus,
            scopeFactory,
            ConferenceRenamedEventType,
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<IConferenceDetailsUpdatedEventHandler>(
            eventBus,
            scopeFactory,
            ConferenceDetailsUpdatedEventType,
            (h, e) => h.Handle(e)
        );

        // Conference BC: the conference's status, which decides whether it still takes submissions
        SubscribeHandler<IConferenceStatusChangedEventHandler>(
            eventBus,
            scopeFactory,
            ConferenceStatusChangedEventType,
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
