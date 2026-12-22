using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Conference.Persistence.Projections;

/// <summary>
/// A co-speaker as embedded in a <see cref="ConferenceTalkDocument"/>: the profile details as they
/// were when the submission was registered, not a live reference to the speaker's profile.
/// </summary>
public class ConferenceTalkCoSpeakerDocument
{
    [BsonElement("speakerId")]
    [BsonRepresentation(BsonType.String)]
    public string SpeakerId { get; set; } = string.Empty;

    [BsonElement("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [BsonElement("lastName")]
    public string LastName { get; set; } = string.Empty;

    [BsonElement("biography")]
    public string Biography { get; set; } = string.Empty;

    [BsonElement("company")]
    public string? Company { get; set; }

    [BsonElement("links")]
    public List<string> Links { get; set; } = new();
}
