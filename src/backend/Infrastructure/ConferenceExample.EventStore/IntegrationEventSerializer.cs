using System.Text.Json;

namespace ConferenceExample.EventStore;

/// <summary>
/// Turns integration events into the envelope they travel in and back. Reading is strict about the
/// consumer's contract: a field it expects must be there, and must not be null unless the consumer
/// allows it. Fields the consumer does not declare are ignored.
/// </summary>
public static class IntegrationEventSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>
    /// Wraps the event for delivery. The source id and version are those of the stream it comes
    /// from: events of one source are delivered in version order, and consumers guard their
    /// projections with the version.
    /// </summary>
    public static StoredEvent ToMessage<TEvent>(
        TEvent integrationEvent,
        Guid sourceId,
        long sourceVersion,
        DateTimeOffset occurredAt,
        Guid messageId
    )
        where TEvent : IIntegrationEvent =>
        new(
            messageId,
            sourceId,
            TEvent.EventType,
            JsonSerializer.Serialize(integrationEvent, Options),
            occurredAt,
            sourceVersion
        );

    public static TEvent Deserialize<TEvent>(StoredEvent message)
        where TEvent : IIntegrationEvent =>
        JsonSerializer.Deserialize<TEvent>(message.Payload, Options)
        ?? throw new InvalidOperationException(
            $"Integration event {message.EventType} {message.Id} is empty."
        );
}
