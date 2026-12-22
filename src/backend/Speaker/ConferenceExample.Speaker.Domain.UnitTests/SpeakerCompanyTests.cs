using ConferenceExample.Speaker.Domain.SpeakerManagement;

namespace ConferenceExample.Speaker.Domain.UnitTests;

public class SpeakerCompanyTests
{
    [Fact]
    public void Constructor_Text_SetsValue()
    {
        Assert.Equal("Example GmbH", new SpeakerCompany("Example GmbH").Value);
    }

    [Fact]
    public void Constructor_TextOfMaximumLength_Succeeds()
    {
        var text = new string('a', SpeakerCompany.MaxLength);

        Assert.Equal(SpeakerCompany.MaxLength, new SpeakerCompany(text).Value.Length);
    }

    [Fact]
    public void Constructor_TextLongerThanMaximum_ThrowsArgumentException()
    {
        var text = new string('a', SpeakerCompany.MaxLength + 1);

        var exception = Assert.Throws<ArgumentException>(() => new SpeakerCompany(text));
        Assert.Contains($"{SpeakerCompany.MaxLength} characters", exception.Message);
    }

    [Fact]
    public void MaxLength_Is100() => Assert.Equal(100, SpeakerCompany.MaxLength);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankText_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new SpeakerCompany(value));
    }

    [Fact]
    public void Constructor_NullValue_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new SpeakerCompany(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \t\r\n ")]
    public void FromOptional_NothingButWhiteSpace_ReturnsNull(string? text)
    {
        Assert.Null(SpeakerCompany.FromOptional(text));
    }

    [Fact]
    public void FromOptional_Text_DropsSurroundingWhiteSpace()
    {
        Assert.Equal("Example GmbH", SpeakerCompany.FromOptional("  Example GmbH\n")?.Value);
    }

    [Fact]
    public void FromOptional_TextOfMaximumLengthWithWhiteSpaceAround_Succeeds()
    {
        var text = new string('a', SpeakerCompany.MaxLength);

        Assert.Equal(text, SpeakerCompany.FromOptional($" {text} ")?.Value);
    }

    [Fact]
    public void FromOptional_TextLongerThanMaximum_ThrowsArgumentException()
    {
        var text = new string('a', SpeakerCompany.MaxLength + 1);

        Assert.Throws<ArgumentException>(() => SpeakerCompany.FromOptional(text));
    }
}
