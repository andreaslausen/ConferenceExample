namespace ConferenceExample.EventStore;

/// <summary>
/// Subscribers to integration events — the only way one bounded context hears of another. Kept
/// apart from <see cref="IEventBus"/>, which carries a context's own domain events to its own
/// projections.
/// </summary>
public interface IIntegrationEventBus : IEventBus;
