namespace ConferenceExample.Speaker.Domain.UnitTests;

using ConferenceExample.Speaker.Domain.ValueObjects;

public class SearchTermTests
{
    [Fact]
    public void MinLength_IsThree()
    {
        Assert.Equal(3, SearchTerm.MinLength);
    }

    [Fact]
    public void Constructor_ValidTerm_SetsValueAndTokens()
    {
        var term = new SearchTerm("Jane");

        Assert.Equal("Jane", term.Value);
        Assert.Equal(["Jane"], term.Tokens);
    }

    [Fact]
    public void Constructor_ExactlyMinLength_DoesNotThrow()
    {
        var term = new SearchTerm("Doe");

        Assert.Equal("Doe", term.Value);
    }

    [Fact]
    public void Constructor_OneBelowMinLength_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new SearchTerm("Do"));
    }

    [Fact]
    public void Constructor_SeveralWords_SplitsIntoTokens()
    {
        var term = new SearchTerm("Jane Doe");

        Assert.Equal("Jane Doe", term.Value);
        Assert.Equal(["Jane", "Doe"], term.Tokens);
    }

    [Fact]
    public void Constructor_SurroundingAndRepeatedWhitespace_IsNormalized()
    {
        var term = new SearchTerm("  Jane \t  Doe  ");

        Assert.Equal("Jane Doe", term.Value);
        Assert.Equal(["Jane", "Doe"], term.Tokens);
    }

    [Fact]
    public void Constructor_ShortWordsWhoseNormalizedLengthIsMinLength_DoesNotThrow()
    {
        var term = new SearchTerm("a  b");

        Assert.Equal("a b", term.Value);
    }

    [Fact]
    public void Constructor_PaddingDoesNotCountTowardsMinLength_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new SearchTerm("a    "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyOrWhitespace_ThrowsArgumentException(string value)
    {
        Assert.Throws<ArgumentException>(() => new SearchTerm(value));
    }

    [Fact]
    public void Constructor_Null_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new SearchTerm(null!));
    }

    [Fact]
    public void Equality_SameValue_AreEqual()
    {
        Assert.Equal(new SearchTerm("Jane"), new SearchTerm("Jane"));
    }
}
