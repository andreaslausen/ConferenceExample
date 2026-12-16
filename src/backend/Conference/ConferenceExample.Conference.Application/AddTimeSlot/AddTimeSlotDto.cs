namespace ConferenceExample.Conference.Application.AddTimeSlot;

public class AddTimeSlotDto
{
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
}
