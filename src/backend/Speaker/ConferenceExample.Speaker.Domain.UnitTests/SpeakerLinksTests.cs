using ConferenceExample.Speaker.Domain.SpeakerManagement;

namespace ConferenceExample.Speaker.Domain.UnitTests;

public class SpeakerLinksTests
{
    [Fact]
    public void None_HasNoLinks()
    {
        Assert.Null(SpeakerLinks.None.Website);
        Assert.Empty(SpeakerLinks.None.Additional);
    }

    [Fact]
    public void MaxAdditionalLinks_Is3() => Assert.Equal(3, SpeakerLinks.MaxAdditionalLinks);

    [Fact]
    public void Constructor_WebsiteAndAdditionalLinks_KeepsThem()
    {
        // Arrange
        var website = new SpeakerLink("https://example.com");
        var additional = new List<SpeakerLink> { new("https://blog.example.com") };

        // Act
        var links = new SpeakerLinks(website, additional);

        // Assert
        Assert.Equal(website, links.Website);
        Assert.Equal(additional, links.Additional);
    }

    [Fact]
    public void Constructor_UpToTheMaximumOfAdditionalLinks_Succeeds()
    {
        var additional = Enumerable
            .Range(1, SpeakerLinks.MaxAdditionalLinks)
            .Select(i => new SpeakerLink($"https://example.com/{i}"))
            .ToList();

        Assert.Equal(3, new SpeakerLinks(null, additional).Additional.Count);
    }

    [Fact]
    public void Constructor_MoreThanTheMaximumOfAdditionalLinks_ThrowsArgumentException()
    {
        var additional = Enumerable
            .Range(1, SpeakerLinks.MaxAdditionalLinks + 1)
            .Select(i => new SpeakerLink($"https://example.com/{i}"))
            .ToList();

        var exception = Assert.Throws<ArgumentException>(() => new SpeakerLinks(null, additional));
        Assert.Contains("at most 3 further links", exception.Message);
    }

    [Fact]
    public void Constructor_NullAdditionalLinks_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new SpeakerLinks(null, null!));
    }

    [Fact]
    public void FromOptional_Nothing_IsNone()
    {
        var links = SpeakerLinks.FromOptional(null, null);

        Assert.Null(links.Website);
        Assert.Empty(links.Additional);
    }

    [Fact]
    public void FromOptional_WebsiteAndLinks_ParsesThem()
    {
        // Act
        var links = SpeakerLinks.FromOptional(
            " https://example.com ",
            ["https://blog.example.com", "https://social.example.com/me"]
        );

        // Assert
        Assert.Equal("https://example.com", links.Website?.Value);
        Assert.Equal(
            ["https://blog.example.com", "https://social.example.com/me"],
            links.Additional.Select(l => l.Value)
        );
    }

    [Fact]
    public void FromOptional_BlankEntries_AreLeftOut()
    {
        // Act
        var links = SpeakerLinks.FromOptional("  ", ["", "https://blog.example.com", "   "]);

        // Assert
        Assert.Null(links.Website);
        Assert.Equal("https://blog.example.com", Assert.Single(links.Additional).Value);
    }

    [Fact]
    public void FromOptional_InvalidLink_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            SpeakerLinks.FromOptional("https://example.com", ["nonsense"])
        );
        Assert.Throws<ArgumentException>(() => SpeakerLinks.FromOptional("nonsense", []));
    }

    [Fact]
    public void FromOptional_TooManyLinks_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            SpeakerLinks.FromOptional(
                null,
                [
                    "https://a.example.com",
                    "https://b.example.com",
                    "https://c.example.com",
                    "https://d.example.com",
                ]
            )
        );
    }
}
