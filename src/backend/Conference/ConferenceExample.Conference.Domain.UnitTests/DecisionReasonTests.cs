using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class DecisionReasonTests
{
    [Fact]
    public void Constructor_Text_SetsValue()
    {
        // Act
        var reason = new DecisionReason("The topic is not a fit for this conference.");

        // Assert
        Assert.Equal("The topic is not a fit for this conference.", reason.Value);
    }

    [Fact]
    public void Constructor_TextOfMaximumLength_Succeeds()
    {
        // Arrange
        var text = new string('a', DecisionReason.MaxLength);

        // Act
        var reason = new DecisionReason(text);

        // Assert
        Assert.Equal(DecisionReason.MaxLength, reason.Value.Length);
    }

    [Fact]
    public void Constructor_TextLongerThanMaximum_ThrowsArgumentException()
    {
        // Arrange
        var text = new string('a', DecisionReason.MaxLength + 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => new DecisionReason(text));
        Assert.Contains($"{DecisionReason.MaxLength} characters", exception.Message);
    }

    [Fact]
    public void MaxLength_Is1000() => Assert.Equal(1000, DecisionReason.MaxLength);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankText_ThrowsArgumentException(string value)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new DecisionReason(value));
    }

    [Fact]
    public void Constructor_NullValue_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new DecisionReason(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\r\n ")]
    public void FromOptional_NothingButWhiteSpace_ReturnsNull(string? text)
    {
        // Act & Assert
        Assert.Null(DecisionReason.FromOptional(text));
    }

    [Fact]
    public void FromOptional_Text_DropsSurroundingWhiteSpace()
    {
        // Act
        var reason = DecisionReason.FromOptional("  Not a fit.\n");

        // Assert
        Assert.Equal("Not a fit.", reason?.Value);
    }

    [Fact]
    public void FromOptional_TextOfMaximumLengthWithWhiteSpaceAround_Succeeds()
    {
        // Arrange
        var text = new string('a', DecisionReason.MaxLength);

        // Act
        var reason = DecisionReason.FromOptional($" {text} ");

        // Assert
        Assert.Equal(text, reason?.Value);
    }

    [Fact]
    public void FromOptional_TextLongerThanMaximum_ThrowsArgumentException()
    {
        // Arrange
        var text = new string('a', DecisionReason.MaxLength + 1);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => DecisionReason.FromOptional(text));
    }
}
