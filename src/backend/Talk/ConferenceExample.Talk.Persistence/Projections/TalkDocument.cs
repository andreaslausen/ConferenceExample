using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Talk.Persistence.Projections;

public class TalkDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("abstract")]
    public string Abstract { get; set; } = string.Empty;

    [BsonElement("speakerId")]
    [BsonRepresentation(BsonType.String)]
    public string SpeakerId { get; set; } = string.Empty;

    [BsonElement("coSpeakerIds")]
    [BsonRepresentation(BsonType.String)]
    public List<string> CoSpeakerIds { get; set; } = new();

    /// <summary>Speakers invited as co-speaker who have not answered yet.</summary>
    [BsonElement("invitedSpeakerIds")]
    [BsonRepresentation(BsonType.String)]
    public List<string> InvitedSpeakerIds { get; set; } = new();

    [BsonElement("tags")]
    public List<string> Tags { get; set; } = new();

    [BsonElement("language")]
    public string? Language { get; set; }

    [BsonElement("level")]
    public string? Level { get; set; }

    [BsonElement("organizerNotes")]
    public string? OrganizerNotes { get; set; }

    [BsonElement("submissionCount")]
    public int SubmissionCount { get; set; }

    [BsonElement("createdAt")]
    public DateTimeOffset CreatedAt { get; set; }

    [BsonElement("lastModifiedAt")]
    public DateTimeOffset LastModifiedAt { get; set; }

    [BsonElement("version")]
    public long Version { get; set; } = -1;
}
