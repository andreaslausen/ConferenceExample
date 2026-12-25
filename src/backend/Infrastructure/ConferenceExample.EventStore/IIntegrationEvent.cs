namespace ConferenceExample.EventStore;

/// <summary>
/// An event one bounded context tells the others: its public contract, as opposed to the domain
/// events it persists. The publisher declares the full record, each consumer its own copy with
/// only what it reads; <see cref="EventType"/> (name and version) and the property names are what
/// the two have in common.
/// </summary>
public interface IIntegrationEvent
{
    static abstract string EventType { get; }
}
