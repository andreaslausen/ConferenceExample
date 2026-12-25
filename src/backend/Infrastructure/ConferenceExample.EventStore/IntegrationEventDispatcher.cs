using Microsoft.Extensions.Logging;

namespace ConferenceExample.EventStore;

/// <summary>
/// Delivers the integration events to the subscribers of the other bounded contexts, with the same
/// guarantees as <see cref="OutboxDispatcher"/> gives the domain events.
/// </summary>
public class IntegrationEventDispatcher(
    MongoDbIntegrationEventLog log,
    IIntegrationEventBus eventBus,
    ILogger<IntegrationEventDispatcher> logger
) : OutboxDispatcher(log, eventBus, logger);
