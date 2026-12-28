namespace ConferenceExample.EventStore;

/// <summary>
/// An event handler needs data that another event has yet to bring. There is no order between the
/// events of different aggregates, nor between domain and integration events, so this is expected
/// now and then: thrown from a handler, it has the delivery retried until the data is there.
/// </summary>
public class NotProjectedYetException(string message) : Exception(message);
