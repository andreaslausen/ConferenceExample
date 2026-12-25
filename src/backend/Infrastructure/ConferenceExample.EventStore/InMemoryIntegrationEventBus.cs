using Microsoft.Extensions.Logging;

namespace ConferenceExample.EventStore;

public class InMemoryIntegrationEventBus(ILogger<InMemoryIntegrationEventBus> logger)
    : InMemoryEventBus(logger),
        IIntegrationEventBus;
