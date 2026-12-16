using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ConferenceExample.Talk.Persistence.Projections;

/// <summary>
/// Conference names replicated from the Conference BC, so a speaker's submission list can say
/// where a talk went instead of showing a bare id.
/// </summary>
public class ConferenceDocument
{
    public const string CollectionName = "talk_conference_replica";

    [BsonId]
    [BsonRepresentation(BsonType.String)]
    [BsonElement("_id")]
    public string Id { get; set; } = string.Empty;

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The conference's status as of <see cref="Version"/>, kept as the name the Conference BC uses.
    /// Empty for copies written before the status was replicated: such a conference is simply not
    /// known to be past its call for speakers.
    /// </summary>
    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// The last moment a talk can be submitted, as of <see cref="Version"/>; none when the
    /// conference has no deadline. Stored as a point in time (UTC) so it can be compared in a query.
    /// </summary>
    [BsonElement("submissionDeadline")]
    [BsonRepresentation(BsonType.DateTime)]
    public DateTimeOffset? SubmissionDeadline { get; set; }

    /// <summary>
    /// Whether the conference has published its program, which can no longer be undone. A talk
    /// accepted by such a conference is part of that program.
    /// </summary>
    [BsonElement("programPublished")]
    public bool ProgramPublished { get; set; }

    /// <summary>
    /// Version of the conference's event stream this copy reflects, so an event delivered again —
    /// or out of date — does not overwrite a newer name.
    /// </summary>
    [BsonElement("version")]
    public long Version { get; set; } = -1;
}
