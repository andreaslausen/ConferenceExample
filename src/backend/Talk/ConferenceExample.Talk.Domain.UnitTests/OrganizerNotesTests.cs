using ConferenceExample.Talk.Domain.TalkManagement;

namespace ConferenceExample.Talk.Domain.UnitTests;

public class OrganizerNotesTests
{
    [Fact]
    public void Constructor_Text_SetsValue()
    {
        // Act
        var notes = new OrganizerNotes("Needs a projector.");

        // Assert
        Assert.Equal("Needs a projector.", notes.Value);
    }

    [Fact]
    public void Constructor_TextOfMaximumLength_Succeeds()
    {
        // Arrange
        var text = new string('a', OrganizerNotes.MaxLength);

        // Act
        var notes = new OrganizerNotes(text);

        // Assert
        Assert.Equal(OrganizerNotes.MaxLength, notes.Value.Length);
    }

    [Fact]
    public void Constructor_TextLongerThanMaximum_ThrowsArgumentException()
    {
        // Arrange
        var text = new string('a', OrganizerNotes.MaxLength + 1);

        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => new OrganizerNotes(text));
        Assert.Contains($"{OrganizerNotes.MaxLength} characters", exception.Message);
    }

    [Fact]
    public void MaxLength_Is2000() => Assert.Equal(2000, OrganizerNotes.MaxLength);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankText_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new OrganizerNotes(value));
    }

    [Fact]
    public void Constructor_NullValue_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new OrganizerNotes(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\r\n ")]
    public void FromOptional_NothingButWhiteSpace_ReturnsNull(string? text)
    {
        Assert.Null(OrganizerNotes.FromOptional(text));
    }

    [Fact]
    public void FromOptional_Text_DropsSurroundingWhiteSpace()
    {
        // Act
        var notes = OrganizerNotes.FromOptional("  Needs a projector.\n");

        // Assert
        Assert.Equal("Needs a projector.", notes?.Value);
    }

    [Fact]
    public void FromOptional_TextOfMaximumLengthWithWhiteSpaceAround_Succeeds()
    {
        // Arrange
        var text = new string('a', OrganizerNotes.MaxLength);

        // Act
        var notes = OrganizerNotes.FromOptional($" {text} ");

        // Assert
        Assert.Equal(text, notes?.Value);
    }

    [Fact]
    public void FromOptional_TextLongerThanMaximum_ThrowsArgumentException()
    {
        // Arrange
        var text = new string('a', OrganizerNotes.MaxLength + 1);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => OrganizerNotes.FromOptional(text));
    }
}
