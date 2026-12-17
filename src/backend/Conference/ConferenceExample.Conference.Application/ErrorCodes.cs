namespace ConferenceExample.Conference.Application;

/// <summary>
/// Stable identifiers of failures the UI tells apart (sent as the <c>errorCode</c> of the
/// problem). The frontend maps them to texts; never change a value that has been released.
/// </summary>
internal static class ErrorCodes
{
    public const string ConferenceNameTaken = "conference-name-taken";
}
