using ConferenceExample.Conference.Domain.ConferenceManagement;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Conference.Persistence.Projections;

public class ConferenceDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("start")]
    public DateTimeOffset? Start { get; set; }

    [BsonElement("end")]
    public DateTimeOffset? End { get; set; }

    [BsonElement("locationName")]
    public string? LocationName { get; set; }

    [BsonElement("street")]
    public string? Street { get; set; }

    [BsonElement("city")]
    public string? City { get; set; }

    [BsonElement("state")]
    public string? State { get; set; }

    [BsonElement("postalCode")]
    public string? PostalCode { get; set; }

    [BsonElement("country")]
    public string? Country { get; set; }

    [BsonElement("description")]
    public string? Description { get; set; }

    [BsonElement("website")]
    public string? Website { get; set; }

    [BsonElement("speakerNotes")]
    public string? SpeakerNotes { get; set; }

    /// <summary>Stored as a point in time (UTC), so it can be compared in a query.</summary>
    [BsonElement("submissionDeadline")]
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset? SubmissionDeadline { get; set; }

    [BsonElement("organizerId")]
    [BsonRepresentation(BsonType.String)]
    public string OrganizerId { get; set; } = string.Empty;

    [BsonElement("status")]
    [BsonRepresentation(BsonType.String)]
    public string Status { get; set; } = nameof(ConferenceStatus.Draft);

    [BsonElement("talkTypes")]
    public List<TalkTypeDocument> TalkTypes { get; set; } = new();

    [BsonElement("rooms")]
    public List<RoomDocument> Rooms { get; set; } = new();

    [BsonElement("timeSlots")]
    public List<TimeSlotDocument> TimeSlots { get; set; } = new();

    [BsonElement("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [BsonElement("lastModifiedAt")]
    public DateTimeOffset LastModifiedAt { get; set; }

    [BsonElement("version")]
    public long Version { get; set; } = -1;

    /// <summary>
    /// Nested class representing a TalkType in the Conference read model.
    /// </summary>
    public class TalkTypeDocument
    {
        [BsonElement("id")]
        [BsonRepresentation(BsonType.String)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("durationInMinutes")]
        public int DurationInMinutes { get; set; }
    }

    /// <summary>
    /// Nested class representing a TimeSlot in the Conference read model.
    /// </summary>
    public class TimeSlotDocument
    {
        [BsonElement("id")]
        [BsonRepresentation(BsonType.String)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("start")]
        public DateTimeOffset Start { get; set; }

        [BsonElement("end")]
        public DateTimeOffset End { get; set; }
    }

    /// <summary>
    /// Nested class representing a Room in the Conference read model.
    /// </summary>
    public class RoomDocument
    {
        [BsonElement("id")]
        [BsonRepresentation(BsonType.String)]
        public string Id { get; set; } = string.Empty;

        [BsonElement("name")]
        public string Name { get; set; } = string.Empty;

        [BsonElement("capacity")]
        public int? Capacity { get; set; }
    }
}
