using ConferenceExample.Conference.Domain.TimeSlotManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class TimeSlotTests
{
    [Fact]
    public void Constructor_ValidParameters_InitializesProperties()
    {
        // Arrange
        var id = new TimeSlotId(GuidV7.NewGuid());
        var period = new Time(
            new DateTimeOffset(2027, 5, 18, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 5, 18, 10, 0, 0, TimeSpan.Zero)
        );

        // Act
        var timeSlot = new TimeSlot(id, period);

        // Assert
        Assert.Equal(id, timeSlot.Id);
        Assert.Equal(period, timeSlot.Period);
    }
}
