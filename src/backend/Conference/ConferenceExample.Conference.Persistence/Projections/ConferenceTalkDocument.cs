using ConferenceExample.Conference.Domain.TalkManagement;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Conference.Persistence.Projections;

/// <summary>
/// One talk's submission to this conference. Keyed by conference and talk together, because the
/// same talk can be submitted to several conferences, each with its own review outcome and
/// schedule. Title, abstract, tags and the details of everyone involved — the owner and the
/// co-speakers as they were at submission time — are the snapshot taken when the submission was
/// registered; later edits by the speaker, or changes to the talk's co-speakers, do not reach this
/// document.
/// </summary>
public class ConferenceTalkDocument
{
    public static string BuildId(Guid conferenceId, Guid talkId) => $"{conferenceId}_{talkId}";

    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("talkId")]
    [BsonRepresentation(BsonType.String)]
    public string TalkId { get; set; } = string.Empty;

    [BsonElement("conferenceId")]
    [BsonRepresentation(BsonType.String)]
    public string ConferenceId { get; set; } = string.Empty;

    [BsonElement("title")]
    public string Title { get; set; } = string.Empty;

    [BsonElement("abstract")]
    public string Abstract { get; set; } = string.Empty;

    [BsonElement("speakerId")]
    [BsonRepresentation(BsonType.String)]
    public string SpeakerId { get; set; } = string.Empty;

    [BsonElement("speakerFirstName")]
    public string SpeakerFirstName { get; set; } = string.Empty;

    [BsonElement("speakerLastName")]
    public string SpeakerLastName { get; set; } = string.Empty;

    [BsonElement("speakerBiography")]
    public string SpeakerBiography { get; set; } = string.Empty;

    [BsonElement("speakerCompany")]
    public string? SpeakerCompany { get; set; }

    /// <summary>The speaker's web site first, then their further links, as they were at submission time.</summary>
    [BsonElement("speakerLinks")]
    public List<string> SpeakerLinks { get; set; } = new();

    [BsonElement("coSpeakers")]
    public List<ConferenceTalkCoSpeakerDocument> CoSpeakers { get; set; } = new();

    [BsonElement("talkTypeId")]
    [BsonRepresentation(BsonType.String)]
    public string TalkTypeId { get; set; } = string.Empty;

    [BsonElement("tags")]
    public List<string> Tags { get; set; } = new();

    /// <summary>The language the talk is held in (the Talk BC's <c>TalkLanguage</c> name), if the speaker stated one.</summary>
    [BsonElement("language")]
    public string? Language { get; set; }

    /// <summary>The level of the talk (the Talk BC's <c>TalkLevel</c> name), if the speaker stated one.</summary>
    [BsonElement("level")]
    public string? Level { get; set; }

    /// <summary>
    /// What the speaker wants the organizer to know about the talk. Only the organizer's list reads
    /// it; it is never part of the program.
    /// </summary>
    [BsonElement("organizerNotes")]
    public string? OrganizerNotes { get; set; }

    // Conference BC specific fields (managed by Conference aggregate)
    [BsonElement("status")]
    [BsonRepresentation(BsonType.String)]
    public string Status { get; set; } = nameof(TalkStatus.Submitted);

    /// <summary>
    /// The organizer's reason for the current rejection, if they gave one. Cleared when the talk is
    /// accepted afterwards.
    /// </summary>
    [BsonElement("decisionReason")]
    public string? DecisionReason { get; set; }

    /// <summary>
    /// The organizer's internal rating (1 to 5 stars). Only the organizer's list reads it; it is
    /// never projected into the Talk BC or the program.
    /// </summary>
    [BsonElement("rating")]
    public int? Rating { get; set; }

    /// <summary>The organizer's internal comment, with the same visibility as <see cref="Rating"/>.</summary>
    [BsonElement("reviewComment")]
    public string? ReviewComment { get; set; }

    [BsonElement("slotStart")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? SlotStart { get; set; }

    [BsonElement("slotEnd")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset? SlotEnd { get; set; }

    [BsonElement("roomId")]
    [BsonRepresentation(BsonType.String)]
    public string? RoomId { get; set; }

    [BsonElement("roomName")]
    public string? RoomName { get; set; }

    [BsonElement("submittedAt")]
    public DateTimeOffset SubmittedAt { get; set; }

    [BsonElement("lastModifiedAt")]
    public DateTimeOffset LastModifiedAt { get; set; }

    [BsonElement("version")]
    public long Version { get; set; } = -1;
}
