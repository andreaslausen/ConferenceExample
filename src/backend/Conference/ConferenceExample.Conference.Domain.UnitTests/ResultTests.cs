namespace ConferenceExample.Conference.Domain.UnitTests;

public class ResultTests
{
    private static readonly Error SomeError = Error.NotFound("missing");

    [Fact]
    public void Success_IsSuccessWithoutError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Failure_ExposesError()
    {
        var result = Result.Failure(SomeError);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Same(SomeError, result.Error);
    }

    [Fact]
    public void ImplicitConversionFromError_IsFailure()
    {
        Result result = SomeError;

        Assert.True(result.IsFailure);
        Assert.Same(SomeError, result.Error);
    }

    [Fact]
    public void GenericSuccess_ExposesValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void GenericFailure_ExposesErrorAndHasNoValue()
    {
        var result = Result<int>.Failure(SomeError);

        Assert.True(result.IsFailure);
        Assert.False(result.IsSuccess);
        Assert.Same(SomeError, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void GenericSuccess_AllowsNullableDefaultValues()
    {
        var result = Result<string>.Success("abc");

        Assert.Equal("abc", result.Value);
    }

    [Fact]
    public void ImplicitConversionFromValue_IsSuccess()
    {
        Result<string> result = "value";

        Assert.True(result.IsSuccess);
        Assert.Equal("value", result.Value);
    }

    [Fact]
    public void GenericImplicitConversionFromError_IsFailure()
    {
        Result<string> result = SomeError;

        Assert.True(result.IsFailure);
        Assert.Same(SomeError, result.Error);
    }

    [Fact]
    public void Error_FactoriesSetTypeAndMessage()
    {
        var notFound = Error.NotFound("a");
        var forbidden = Error.Forbidden("b");
        var conflict = Error.Conflict("c");

        Assert.Equal(ErrorType.NotFound, notFound.Type);
        Assert.Equal("a", notFound.Message);
        Assert.Equal(ErrorType.Forbidden, forbidden.Type);
        Assert.Equal("b", forbidden.Message);
        Assert.Equal(ErrorType.Conflict, conflict.Type);
        Assert.Equal("c", conflict.Message);
    }

    [Fact]
    public void Error_WithoutCode_HasNoCode()
    {
        Assert.Null(Error.NotFound("a").Code);
        Assert.Null(Error.Forbidden("b").Code);
        Assert.Null(Error.Conflict("c").Code);
    }

    [Fact]
    public void Error_FactoriesSetTheCode()
    {
        Assert.Equal("code-a", Error.NotFound("a", "code-a").Code);
        Assert.Equal("code-b", Error.Forbidden("b", "code-b").Code);
        Assert.Equal("code-c", Error.Conflict("c", "code-c").Code);
        Assert.Equal(ErrorType.NotFound, Error.NotFound("a", "code-a").Type);
        Assert.Equal(ErrorType.Forbidden, Error.Forbidden("b", "code-b").Type);
        Assert.Equal(ErrorType.Conflict, Error.Conflict("c", "code-c").Type);
        Assert.Equal("c", Error.Conflict("c", "code-c").Message);
    }
}
