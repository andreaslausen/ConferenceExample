namespace ConferenceExample.EventStore;

public interface IEventStore
{
    /// <param name="integrationEvents">
    /// What the other bounded contexts are told about these events. They are stored in the same
    /// transaction, so there is never one without the other.
    /// </param>
    Task AppendEvents(
        Guid aggregateId,
        IEnumerable<StoredEvent> events,
        long expectedVersion,
        IReadOnlyList<StoredEvent>? integrationEvents = null
    );

    Task<IReadOnlyList<StoredEvent>> GetEvents(Guid aggregateId);
}
