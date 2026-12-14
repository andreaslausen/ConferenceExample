namespace ConferenceExample.EventStore;

/// <summary>
/// Durable hand-over of an event to the subscribers. Events that are appended to an event store
/// get their outbox entry automatically, in the same transaction. This interface is for the rare
/// event that has no aggregate stream to be appended to — an integration notification that must
/// still not get lost.
/// </summary>
public interface IEventOutbox
{
    /// <summary>
    /// Queues the event for delivery. Enqueuing an event whose id is already queued (or has been
    /// delivered) does nothing, so a caller that is itself retried can use a deterministic id.
    /// </summary>
    Task Enqueue(StoredEvent storedEvent, CancellationToken cancellationToken = default);
}
