using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// Conference names replicated from the Conference BC, so a speaker's submission list can say
/// where a talk went instead of showing a bare id.
/// </summary>
public class ConferenceDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Version of the conference's event stream this copy reflects, so an event delivered again —
    /// or out of date — does not overwrite a newer name. Copies written before this field existed
    /// have none and accept any event.
    /// </summary>
    [BsonElement("version")]
    [BsonIgnoreIfNull]
    public long? Version { get; set; }
}
