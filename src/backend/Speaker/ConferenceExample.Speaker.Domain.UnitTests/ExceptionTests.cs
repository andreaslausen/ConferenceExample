namespace ConferenceExample.Speaker.Domain.UnitTests;

public class ExceptionTests
{
    [Fact]
    public void DomainException_KeepsMessage()
    {
        Assert.Equal("message", new DomainException("message").Message);
    }

    [Fact]
    public void DomainException_KeepsMessageAndInnerException()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new DomainException("outer", inner);

        Assert.Equal("outer", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
