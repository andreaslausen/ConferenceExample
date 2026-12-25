using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace ConferenceExample.EventStore;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddEventStore(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mongoSettings = configuration.GetSection("Database:MongoDB").Get<MongoDbSettings>()
            ?? new MongoDbSettings();

        var mongoClient = new MongoClient(mongoSettings.ConnectionString);
        var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);

        services.AddSingleton(database);
        services.AddSingleton<IEventBus, InMemoryEventBus>();
        services.AddSingleton<MongoDbOutbox>();
        services.AddSingleton<OutboxDispatcher>();
        services.AddHostedService(sp => sp.GetRequiredService<OutboxDispatcher>());

        // The same once more for what the bounded contexts tell each other.
        services.AddSingleton<IIntegrationEventBus, InMemoryIntegrationEventBus>();
        services.AddSingleton<MongoDbIntegrationEventLog>();
        services.AddSingleton<IIntegrationEventPublisher>(sp =>
            sp.GetRequiredService<MongoDbIntegrationEventLog>()
        );
        services.AddSingleton<IntegrationEventDispatcher>();
        services.AddHostedService(sp => sp.GetRequiredService<IntegrationEventDispatcher>());

        return services;
    }
}
