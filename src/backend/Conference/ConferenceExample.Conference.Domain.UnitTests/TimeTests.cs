using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class TimeTests
{
    [Fact]
    public void Constructor_ValidParameters_InitializesProperties()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(2);

        // Act
        var time = new Time(start, end);

        // Assert
        Assert.Equal(start, time.Start);
        Assert.Equal(end, time.End);
    }

    [Fact]
    public void Equals_SameValues_ReturnsTrue()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddHours(2);
        var time1 = new Time(start, end);
        var time2 = new Time(start, end);

        // Act & Assert
        Assert.Equal(time1, time2);
    }

    [Fact]
    public void Equals_DifferentValues_ReturnsFalse()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var time1 = new Time(start, start.AddHours(2));
        var time2 = new Time(start, start.AddHours(3));

        // Act & Assert
        Assert.NotEqual(time1, time2);
    }

    [Fact]
    public void Constructor_EndBeforeStart_ThrowsArgumentException()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var end = start.AddTicks(-1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => new Time(start, end));
        Assert.Equal("end", exception.ParamName);
    }

    [Fact]
    public void Constructor_EndEqualToStart_IsAllowed()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;

        // Act
        var time = new Time(start, start);

        // Assert
        Assert.Equal(start, time.Start);
        Assert.Equal(start, time.End);
    }

    [Fact]
    public void Duration_IsTheSpanBetweenStartAndEnd()
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var time = new Time(start, start.AddMinutes(45));

        // Act & Assert
        Assert.Equal(TimeSpan.FromMinutes(45), time.Duration);
    }

    [Theory]
    [InlineData(30, 90, true)] // starts inside
    [InlineData(-30, 30, true)] // ends inside
    [InlineData(10, 50, true)] // lies inside
    [InlineData(-30, 90, true)] // contains the other
    [InlineData(0, 60, true)] // identical
    [InlineData(60, 120, false)] // starts exactly when the other ends
    [InlineData(-60, 0, false)] // ends exactly when the other starts
    [InlineData(90, 120, false)] // later
    [InlineData(-120, -90, false)] // earlier
    public void Overlaps_ComparesTheTwoPeriods(
        int otherStartMinutes,
        int otherEndMinutes,
        bool expected
    )
    {
        // Arrange
        var start = DateTimeOffset.UtcNow;
        var time = new Time(start, start.AddMinutes(60));
        var other = new Time(
            start.AddMinutes(otherStartMinutes),
            start.AddMinutes(otherEndMinutes)
        );

        // Act & Assert
        Assert.Equal(expected, time.Overlaps(other));
        Assert.Equal(expected, other.Overlaps(time));
    }
}
