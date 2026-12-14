using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.EventStore;

/// <summary>
/// One event waiting to be delivered to the subscribers. It is written in the same transaction as
/// the event itself (see <see cref="MongoDbEventStore"/>), so an event that is committed always has
/// an entry here until the <see cref="OutboxDispatcher"/> has delivered it.
/// </summary>
public class OutboxEntry
{
    /// <summary>The id of the event — also what makes enqueuing the same event twice a no-op.</summary>
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid Id { get; set; }

    [BsonRepresentation(BsonType.String)]
    public Guid AggregateId { get; set; }

    public string EventType { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }

    public long Version { get; set; }

    /// <summary>When the entry was written; entries are delivered in this order.</summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Set once every subscriber has handled the event. Null while it is still pending.</summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset? DispatchedAt { get; set; }

    /// <summary>How many deliveries have failed so far.</summary>
    public int Attempts { get; set; }

    /// <summary>Earliest time of the next attempt after a failed delivery.</summary>
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset NextAttemptAt { get; set; }

    public string? LastError { get; set; }

    public static OutboxEntry From(StoredEvent storedEvent, DateTimeOffset createdAt) =>
        new()
        {
            Id = storedEvent.Id,
            AggregateId = storedEvent.AggregateId,
            EventType = storedEvent.EventType,
            Payload = storedEvent.Payload,
            OccurredAt = storedEvent.OccurredAt,
            Version = storedEvent.Version,
            CreatedAt = createdAt,
            NextAttemptAt = createdAt,
        };

    public StoredEvent ToStoredEvent() =>
        new(Id, AggregateId, EventType, Payload, OccurredAt, Version);
}
