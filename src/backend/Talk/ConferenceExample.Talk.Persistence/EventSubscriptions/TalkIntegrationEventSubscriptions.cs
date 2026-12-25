using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.ConferenceChanged;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionDecided;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionRegistered;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionRejected;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionScheduleChanged;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.SubmissionWithdrawn;
using ConferenceExample.Talk.Persistence.IntegrationEventHandlers.WithdrawalRefused;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Talk.Persistence.EventSubscriptions;

/// <summary>
/// Wires the Talk BC to what the other contexts tell it: what became of a submission and when it
/// takes place (Conference BC), a conference's name and whether it takes submissions (Conference
/// BC), and which speaker profile belongs to which account (Speaker BC). The answers to a
/// withdrawal request are the one case where a message from the Conference BC changes the talk
/// itself instead of a projection.
/// </summary>
public static class TalkIntegrationEventSubscriptions
{
    public static void Subscribe(IIntegrationEventBus eventBus, IServiceScopeFactory scopeFactory)
    {
        Subscribe<ConferenceChangedIntegrationEvent, IConferenceChangedIntegrationEventHandler>(
            eventBus,
            scopeFactory
        );
        Subscribe<
            SubmissionRegisteredIntegrationEvent,
            ISubmissionRegisteredIntegrationEventHandler
        >(eventBus, scopeFactory);
        Subscribe<SubmissionRejectedIntegrationEvent, ISubmissionRejectedIntegrationEventHandler>(
            eventBus,
            scopeFactory
        );
        Subscribe<SubmissionDecidedIntegrationEvent, ISubmissionDecidedIntegrationEventHandler>(
            eventBus,
            scopeFactory
        );
        Subscribe<
            SubmissionScheduleChangedIntegrationEvent,
            ISubmissionScheduleChangedIntegrationEventHandler
        >(eventBus, scopeFactory);
        Subscribe<SubmissionWithdrawnIntegrationEvent, ISubmissionWithdrawnIntegrationEventHandler>(
            eventBus,
            scopeFactory
        );
        Subscribe<WithdrawalRefusedIntegrationEvent, IWithdrawalRefusedIntegrationEventHandler>(
            eventBus,
            scopeFactory
        );
        Subscribe<
            SpeakerProfileChangedIntegrationEvent,
            ISpeakerProfileChangedIntegrationEventHandler
        >(eventBus, scopeFactory);
    }

    private static void Subscribe<TEvent, THandler>(
        IIntegrationEventBus eventBus,
        IServiceScopeFactory scopeFactory
    )
        where TEvent : IIntegrationEvent
        where THandler : Talk.Domain.IHandler<StoredEvent>
    {
        eventBus.Subscribe(TEvent.EventType, async message =>
        {
            using var scope = scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<THandler>();
            await handler.Handle(message);
        });
    }
}
