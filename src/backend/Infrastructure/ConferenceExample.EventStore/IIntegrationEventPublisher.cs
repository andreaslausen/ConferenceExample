namespace ConferenceExample.EventStore;

/// <summary>
/// Publishes an integration event that no aggregate stream stands behind — the answer of a context
/// about something it does not have. Integration events that follow from domain events are not
/// published this way: they are written together with those (see <see cref="IEventStore"/>).
/// </summary>
public interface IIntegrationEventPublisher
{
    /// <summary>
    /// Queues the message for delivery. Publishing a message whose id has been published before
    /// does nothing, so a caller that is itself retried can use a deterministic id.
    /// </summary>
    Task Publish(StoredEvent message, CancellationToken cancellationToken = default);
}
