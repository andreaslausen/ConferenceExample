namespace ConferenceExample.Conference.Application.ScheduleTalk;

public class ScheduleTalkDto
{
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }

    /// <summary>
    /// Optionally places the talk in a room in the same step. Moving a talk to another time and
    /// room this way is checked as a whole, not as two separate changes.
    /// </summary>
    public Guid? RoomId { get; init; }
}
