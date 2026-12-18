using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class WebsiteTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/conf?year=2027")]
    public void Constructor_AbsoluteHttpOrHttpsUrl_SetsValue(string url)
    {
        // Act
        var website = new Website(url);

        // Assert
        Assert.Equal(url, website.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    public void Constructor_NotAnAbsoluteHttpOrHttpsUrl_ThrowsArgumentException(string value)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new Website(value));
    }

    [Fact]
    public void Constructor_NullValue_ThrowsArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new Website(null!));
    }
}
