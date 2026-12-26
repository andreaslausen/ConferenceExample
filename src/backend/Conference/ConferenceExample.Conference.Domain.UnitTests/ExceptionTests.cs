namespace ConferenceExample.Conference.Domain.UnitTests;

public class ExceptionTests
{
    [Fact]
    public void DomainException_KeepsMessageAndInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new DomainException("outer", inner);

        Assert.Equal("outer", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }

    [Fact]
    public void NotPartOfConferenceException_KeepsMessageAndInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new NotPartOfConferenceException("outer", inner);

        Assert.Equal("outer", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
