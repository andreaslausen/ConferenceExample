using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// When one speaker last looked at one talk (the owner and every co-speaker have their own), so the
/// speaker can be told what the conference decided or scheduled since. Projected from
/// <c>TalkSeenBySpeakerEvent</c>.
/// </summary>
public class TalkSeenDocument
{
    public const string CollectionName = "talk_seen_readmodels";

    public static string BuildId(Guid speakerId, Guid talkId) => $"{speakerId}_{talkId}";

    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("speakerId")]
    [BsonRepresentation(BsonType.String)]
    public string SpeakerId { get; set; } = string.Empty;

    [BsonElement("talkId")]
    [BsonRepresentation(BsonType.String)]
    public string TalkId { get; set; } = string.Empty;

    [BsonElement("seenAt")]
    [BsonRepresentation(BsonType.String)]
    public DateTimeOffset SeenAt { get; set; }

    /// <summary>The talk's stream version of the event this reflects.</summary>
    [BsonElement("version")]
    public long Version { get; set; }
}
