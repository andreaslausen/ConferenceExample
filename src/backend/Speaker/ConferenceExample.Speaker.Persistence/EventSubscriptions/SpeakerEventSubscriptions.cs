using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Domain.SpeakerManagement.Events;
using ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileCreated;
using ConferenceExample.Speaker.Persistence.EventHandlers.SpeakerProfileUpdated;
using Microsoft.Extensions.DependencyInjection;

namespace ConferenceExample.Speaker.Persistence.EventSubscriptions;

/// <summary>
/// Wires Speaker BC read-model handlers to the in-memory event bus. The Speaker BC is a source
/// context: it publishes profiles for Talk and Conference as integration events, and consumes none.
/// </summary>
public static class SpeakerEventSubscriptions
{
    public static void Subscribe(IEventBus eventBus, IServiceScopeFactory scopeFactory)
    {
        SubscribeHandler<ISpeakerProfileCreatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(SpeakerProfileCreatedEvent),
            (h, e) => h.Handle(e)
        );
        SubscribeHandler<ISpeakerProfileUpdatedEventHandler>(
            eventBus,
            scopeFactory,
            nameof(SpeakerProfileUpdatedEvent),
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
