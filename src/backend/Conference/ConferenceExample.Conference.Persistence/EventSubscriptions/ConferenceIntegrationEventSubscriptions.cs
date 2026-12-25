using ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SpeakerProfileChanged;
using ConferenceExample.Conference.Persistence.IntegrationEventHandlers.SubmissionWithdrawalRequested;
using ConferenceExample.Conference.Persistence.IntegrationEventHandlers.TalkSubmitted;
using ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;
using ConferenceExample.EventStore;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Conference.Persistence.EventSubscriptions;

/// <summary>
/// Wires the Conference BC to what the other contexts tell it: submissions and withdrawal requests
/// from the Talk BC, speaker profiles from the Speaker BC.
/// </summary>
public static class ConferenceIntegrationEventSubscriptions
{
    public static void Subscribe(IIntegrationEventBus eventBus, IServiceScopeFactory scopeFactory)
    {
        Subscribe<TalkSubmittedIntegrationEvent, ITalkSubmittedIntegrationEventHandler>(
            eventBus,
            scopeFactory
        );
        Subscribe<
            SubmissionWithdrawalRequestedIntegrationEvent,
            ISubmissionWithdrawalRequestedIntegrationEventHandler
        >(eventBus, scopeFactory);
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
        where THandler : Conference.Domain.IHandler<StoredEvent>
    {
        eventBus.Subscribe(TEvent.EventType, async message =>
        {
            using var scope = scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<THandler>();
            await handler.Handle(message);
        });
    }
}
