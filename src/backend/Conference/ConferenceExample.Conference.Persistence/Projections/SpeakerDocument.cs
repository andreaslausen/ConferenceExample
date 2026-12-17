using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Conference.Persistence.Projections;

/// <summary>
/// Speaker profiles replicated from the Speaker BC. Read once, when a submission is registered, to
/// freeze the speaker's details into that submission — never read again afterwards, so a speaker
/// updating their profile does not rewrite conferences' history.
/// </summary>
public class SpeakerDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [BsonElement("lastName")]
    public string LastName { get; set; } = string.Empty;

    [BsonElement("biography")]
    public string Biography { get; set; } = string.Empty;

    [BsonElement("company")]
    public string? Company { get; set; }

    /// <summary>The web site first, then the further links.</summary>
    [BsonElement("links")]
    public List<string> Links { get; set; } = new();

    /// <summary>
    /// Version of the speaker's event stream this copy reflects, so an event delivered again — or
    /// out of date — does not overwrite a newer profile.
    /// </summary>
    [BsonElement("version")]
    public long Version { get; set; } = -1;
}
