using ConferenceExample.EventStore;

namespace ConferenceExample.ContractTests;

internal static class PublishedMessages
{
    /// <summary>
    /// Reads the one message of the consumer's event type the way the consumer reads it at runtime.
    /// </summary>
    public static TConsumed Read<TConsumed>(this IReadOnlyList<StoredEvent> messages)
        where TConsumed : IIntegrationEvent =>
        IntegrationEventSerializer.Deserialize<TConsumed>(
            Assert.Single(messages, m => m.EventType == TConsumed.EventType)
        );
}
