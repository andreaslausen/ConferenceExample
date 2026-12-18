using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.RoomManagement;

public class Room(RoomId id, Text name, int? capacity = null)
{
    public const int MinCapacity = 1;

    /// <summary>Ten thousand people: larger than any hall a conference can book.</summary>
    public const int MaxCapacity = 10_000;

    public RoomId Id { get; } = id;
    public Text Name { get; set; } = name;

    /// <summary>How many people the room holds; <c>null</c> when the organizer did not say.</summary>
    public int? Capacity { get; set; } = capacity;
}
