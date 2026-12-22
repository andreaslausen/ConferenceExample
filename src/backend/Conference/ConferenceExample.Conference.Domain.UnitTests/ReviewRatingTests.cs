using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class ReviewRatingTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Constructor_ValueFromOneToFive_SetsValue(int value)
    {
        Assert.Equal(value, new ReviewRating(value).Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public void Constructor_ValueOutsideOneToFive_ThrowsArgumentException(int value)
    {
        var exception = Assert.Throws<ArgumentException>(() => new ReviewRating(value));
        Assert.Contains("between 1 and 5", exception.Message);
    }

    [Fact]
    public void Bounds_AreOneAndFive()
    {
        Assert.Equal(1, ReviewRating.MinValue);
        Assert.Equal(5, ReviewRating.MaxValue);
    }

    [Fact]
    public void FromOptional_Null_ReturnsNull() => Assert.Null(ReviewRating.FromOptional(null));

    [Fact]
    public void FromOptional_Value_ReturnsRating() =>
        Assert.Equal(4, ReviewRating.FromOptional(4)?.Value);

    [Fact]
    public void FromOptional_ValueOutsideOneToFive_ThrowsArgumentException() =>
        Assert.Throws<ArgumentException>(() => ReviewRating.FromOptional(7));
}
