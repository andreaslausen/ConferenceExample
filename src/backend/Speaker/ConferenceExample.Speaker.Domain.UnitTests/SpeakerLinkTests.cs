using ConferenceExample.Speaker.Domain.SpeakerManagement;

namespace ConferenceExample.Speaker.Domain.UnitTests;

public class SpeakerLinkTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/me?ref=conf")]
    public void Constructor_AbsoluteHttpOrHttpsUrl_SetsValue(string url)
    {
        Assert.Equal(url, new SpeakerLink(url).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com")]
    [InlineData("javascript:alert(1)")]
    public void Constructor_NotAnAbsoluteHttpOrHttpsUrl_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() => new SpeakerLink(value));
        Assert.Contains("absolute http or https URL", exception.Message);
    }

    [Fact]
    public void Constructor_NullValue_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new SpeakerLink(null!));
    }

    [Fact]
    public void Constructor_UrlOfMaximumLength_Succeeds()
    {
        var url = "https://example.com/" + new string('a', SpeakerLink.MaxLength - 20);

        Assert.Equal(SpeakerLink.MaxLength, new SpeakerLink(url).Value.Length);
    }

    [Fact]
    public void Constructor_UrlLongerThanMaximum_ThrowsArgumentException()
    {
        var url = "https://example.com/" + new string('a', SpeakerLink.MaxLength - 19);

        var exception = Assert.Throws<ArgumentException>(() => new SpeakerLink(url));
        Assert.Contains($"{SpeakerLink.MaxLength} characters", exception.Message);
    }

    [Fact]
    public void MaxLength_Is200() => Assert.Equal(200, SpeakerLink.MaxLength);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FromOptional_NothingButWhiteSpace_ReturnsNull(string? text)
    {
        Assert.Null(SpeakerLink.FromOptional(text));
    }

    [Fact]
    public void FromOptional_Url_DropsSurroundingWhiteSpace()
    {
        Assert.Equal(
            "https://example.com",
            SpeakerLink.FromOptional("  https://example.com\n")?.Value
        );
    }

    [Fact]
    public void FromOptional_NotAUrl_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => SpeakerLink.FromOptional("not a link"));
    }
}
