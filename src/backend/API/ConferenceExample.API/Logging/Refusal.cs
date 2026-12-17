namespace ConferenceExample.API.Logging;

/// <summary>
/// The error of a failed <c>Result</c>. Every bounded context has its own <c>Result</c> and
/// <c>Error</c> type (they must not share code), so they are read by name here.
/// </summary>
internal sealed record Refusal(string? Type, string? Code)
{
    /// <summary>The refusal in <paramref name="result"/>, or <c>null</c> if it is not a failed result.</summary>
    public static Refusal? From(object? result)
    {
        if (result is null)
        {
            return null;
        }

        var resultType = result.GetType();
        if (resultType.GetProperty("IsFailure")?.GetValue(result) is not true)
        {
            return null;
        }

        var error = resultType.GetProperty("Error")?.GetValue(result);
        if (error is null)
        {
            return new Refusal(null, null);
        }

        var errorType = error.GetType();
        return new Refusal(
            errorType.GetProperty("Type")?.GetValue(error)?.ToString(),
            errorType.GetProperty("Code")?.GetValue(error) as string
        );
    }
}
