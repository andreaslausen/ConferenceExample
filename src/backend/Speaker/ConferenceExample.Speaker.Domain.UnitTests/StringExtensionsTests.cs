using ConferenceExample.Speaker.Domain.Extensions;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;

namespace ConferenceExample.Speaker.Domain.UnitTests;

public class StringExtensionsTests
{
    [Fact]
    public void IsGuidV7_ValidGuidV7String_ReturnsTrue()
    {
        // Arrange
        var guidV7 = GuidV7.NewGuid();
        var guidString = guidV7.Value.ToString();

        // Act
        var result = guidString.IsGuidV7();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsGuidV7_ValidGuidV4String_ReturnsFalse()
    {
        // Arrange
        var guidV4 = new Guid("00000000-0000-4000-8000-000000000000");
        var guidString = guidV4.ToString();

        // Act
        var result = guidString.IsGuidV7();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsGuidV7_InvalidGuidString_ReturnsFalse()
    {
        // Arrange
        var invalidGuid = "not-a-guid";

        // Act
        var result = invalidGuid.IsGuidV7();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsGuidV7_NullString_ReturnsFalse()
    {
        // Arrange
        string? nullString = null;

        // Act
        var result = nullString!.IsGuidV7();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsGuidV7_EmptyString_ReturnsFalse()
    {
        // Arrange
        var emptyString = string.Empty;

        // Act
        var result = emptyString.IsGuidV7();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsGuidV7_WhitespaceString_ReturnsFalse()
    {
        // Arrange
        var whitespace = "   ";

        // Act
        var result = whitespace.IsGuidV7();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsGuidV7_EmptyGuidString_ReturnsFalse()
    {
        // Arrange
        var emptyGuid = Guid.Empty.ToString();

        // Act
        var result = emptyGuid.IsGuidV7();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void ToGuid_ValidGuidString_ReturnsTheGuid()
    {
        var guid = Guid.CreateVersion7();

        Assert.Equal(guid, guid.ToString().ToGuid());
    }
}
