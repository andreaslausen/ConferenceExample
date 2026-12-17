namespace ConferenceExample.Conference.Application.AddRoom;

public class AddRoomDto
{
    public required string Name { get; init; }

    /// <summary>How many people the room holds; leave out when not known.</summary>
    public int? Capacity { get; init; }
}
