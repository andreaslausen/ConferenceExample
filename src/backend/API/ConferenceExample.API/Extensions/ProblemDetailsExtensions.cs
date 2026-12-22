namespace ConferenceExample.API.Extensions;

/// <summary>
/// Names of the extension members this API adds to its <c>ProblemDetails</c> responses.
/// </summary>
public static class ProblemDetailsExtensions
{
    /// <summary>
    /// A stable, machine-readable code (e.g. <c>conference-name-taken</c>) for failures a client
    /// tells apart without reading the English <c>detail</c>. Optional: a problem without one is
    /// described by its status and detail only.
    /// </summary>
    public const string ErrorCode = "errorCode";
}
