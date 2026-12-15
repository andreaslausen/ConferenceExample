namespace ConferenceExample.Conference.Domain.ValueObjects;

/// <summary>
/// A period of time. The end may equal the start (e.g. a single-day event given by date only),
/// but never lies before it.
/// </summary>
public record Time
{
    public Time(DateTimeOffset start, DateTimeOffset end)
    {
        if (end < start)
        {
            throw new ArgumentException("End must not be before start.", nameof(end));
        }

        Start = start;
        End = end;
    }

    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }
}
