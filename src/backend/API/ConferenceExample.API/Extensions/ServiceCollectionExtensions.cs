using ConferenceExample.Conference.Persistence.EventSubscriptions;
using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Persistence.EventSubscriptions;
using ConferenceExample.Talk.Persistence.EventSubscriptions;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Extension methods for registering event bus subscriptions.
/// Delegates to bounded context-specific subscription classes for better organization.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static WebApplication AddEventBusSubscriptions(this WebApplication app)
    {
        var eventBus = app.Services.GetRequiredService<IEventBus>();
        var scopeFactory = app.Services.GetRequiredService<IServiceScopeFactory>();

        // Each context's projections of its own domain events
        SpeakerEventSubscriptions.Subscribe(eventBus, scopeFactory);
        TalkEventSubscriptions.Subscribe(eventBus, scopeFactory);
        ConferenceEventSubscriptions.Subscribe(eventBus, scopeFactory);

        // What the contexts tell each other. The Speaker BC consumes nothing.
        var integrationEventBus = app.Services.GetRequiredService<IIntegrationEventBus>();
        TalkIntegrationEventSubscriptions.Subscribe(integrationEventBus, scopeFactory);
        ConferenceIntegrationEventSubscriptions.Subscribe(integrationEventBus, scopeFactory);

        return app;
    }
}
