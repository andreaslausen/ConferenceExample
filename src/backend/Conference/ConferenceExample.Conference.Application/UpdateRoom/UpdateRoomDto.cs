namespace ConferenceExample.Conference.Application.UpdateRoom;

/// <summary>The room as it is to be: name and capacity are replaced as a whole.</summary>
public class UpdateRoomDto
{
    public required string Name { get; init; }

    /// <summary>How many people the room holds; leave out when not known.</summary>
    public int? Capacity { get; init; }
}
