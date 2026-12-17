using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class ReviewCommentTests
{
    [Fact]
    public void Constructor_Text_SetsValue()
    {
        // Act
        var comment = new ReviewComment("Strong abstract.");

        // Assert
        Assert.Equal("Strong abstract.", comment.Value);
    }

    [Fact]
    public void Constructor_TextOfMaximumLength_Succeeds()
    {
        // Arrange
        var text = new string('a', ReviewComment.MaxLength);

        // Act
        var comment = new ReviewComment(text);

        // Assert
        Assert.Equal(ReviewComment.MaxLength, comment.Value.Length);
    }

    [Fact]
    public void Constructor_TextLongerThanMaximum_ThrowsArgumentException()
    {
        // Arrange
        var text = new string('a', ReviewComment.MaxLength + 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => new ReviewComment(text));
        Assert.Contains($"{ReviewComment.MaxLength} characters", exception.Message);
    }

    [Fact]
    public void MaxLength_Is2000() => Assert.Equal(2000, ReviewComment.MaxLength);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankText_ThrowsArgumentException(string value)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new ReviewComment(value));
    }

    [Fact]
    public void Constructor_NullValue_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new ReviewComment(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\r\n ")]
    public void FromOptional_NothingButWhiteSpace_ReturnsNull(string? text)
    {
        // Act & Assert
        Assert.Null(ReviewComment.FromOptional(text));
    }

    [Fact]
    public void FromOptional_Text_DropsSurroundingWhiteSpace()
    {
        // Act
        var comment = ReviewComment.FromOptional("  Needs a demo.\n");

        // Assert
        Assert.Equal("Needs a demo.", comment?.Value);
    }

    [Fact]
    public void FromOptional_TextOfMaximumLengthWithWhiteSpaceAround_Succeeds()
    {
        // Arrange
        var text = new string('a', ReviewComment.MaxLength);

        // Act
        var comment = ReviewComment.FromOptional($" {text} ");

        // Assert
        Assert.Equal(text, comment?.Value);
    }

    [Fact]
    public void FromOptional_TextLongerThanMaximum_ThrowsArgumentException()
    {
        // Arrange
        var text = new string('a', ReviewComment.MaxLength + 1);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => ReviewComment.FromOptional(text));
    }
}
