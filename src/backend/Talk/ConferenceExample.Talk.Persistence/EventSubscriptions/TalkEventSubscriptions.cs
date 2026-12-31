using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerAdded;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationDeclined;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvitationWithdrawn;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerInvited;
using ConferenceExample.Talk.Persistence.EventHandlers.CoSpeakerRemoved;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkAbstractEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkCreated;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkDeleted;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkDetailsEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSeenBySpeaker;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmissionKept;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkSubmittedToConference;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTagAdded;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTagRemoved;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkTitleEdited;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawalRequested;
using ConferenceExample.Talk.Persistence.EventHandlers.TalkWithdrawnFromConference;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Talk.Persistence.EventSubscriptions;

/// <summary>
/// Wires Talk BC read-model handlers to the in-memory event bus. These are the context's own domain
/// events; what other contexts tell it comes through <see cref="TalkIntegrationEventSubscriptions"/>.
/// Each event is dispatched to its own handler.
/// </summary>
public static class TalkEventSubscriptions
{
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
