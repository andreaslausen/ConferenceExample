using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.ConferenceManagement;

/// <summary>
/// Entity representing a TalkType within a Conference.
/// TalkTypes define the different types of talks (e.g., Workshop, Keynote, Regular Talk)
/// that can be submitted to a conference.
/// </summary>
public class TalkType
{
    public const int MinDurationInMinutes = 1;

    /// <summary>12 hours: longer than any session or workshop that fits into a conference day.</summary>
    public const int MaxDurationInMinutes = 720;

    public TalkTypeId Id { get; }
    public Text Name { get; }
    public int DurationInMinutes { get; }

    internal TalkType(TalkTypeId id, Text name, int durationInMinutes)
    {
        Id = id;
        Name = name;
        DurationInMinutes = durationInMinutes;
    }
}
