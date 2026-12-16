using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.TimeSlotManagement;

/// <summary>
/// A bookable period in the conference's schedule grid. Talks are scheduled into a slot's period
/// (see <c>Conference.ScheduleTalk</c>); the slot itself exists independently of any talk.
/// </summary>
public class TimeSlot(TimeSlotId id, Time period)
{
    public TimeSlotId Id { get; } = id;
    public Time Period { get; } = period;
}
