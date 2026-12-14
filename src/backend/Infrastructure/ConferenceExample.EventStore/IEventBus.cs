namespace ConferenceExample.EventStore;

public interface IEventBus
{
    void Subscribe(string eventType, Func<StoredEvent, Task> handler);

    /// <summary>
    /// Runs every handler subscribed to the event's type and completes when all have finished.
    /// Every handler is run even if an earlier one fails; if any failed, the failures are thrown
    /// together as an <see cref="AggregateException"/>. Only the <see cref="OutboxDispatcher"/>
    /// calls this — it is the one place that decides what a failed delivery means.
    /// </summary>
    Task Dispatch(StoredEvent storedEvent, CancellationToken cancellationToken = default);
}
