using Microsoft.Extensions.Logging;

namespace ConferenceExample.EventStore;

/// <summary>
/// How serious a failed delivery is. Some failures are part of normal operation and gone with the
/// next attempt: the event was early (<see cref="NotProjectedYetException"/>) or two handlers
/// changed the same thing at once (<see cref="ConcurrencyException"/>). They are warnings, so that
/// they do not hide the real errors.
/// </summary>
internal static class DeliveryFailure
{
    /// <summary>
    /// Attempts (about 8 seconds with the growing delay) after which even an expected failure is an
    /// error, because it should have been over by then.
    /// </summary>
    private const int ExpectedAttempts = 5;

    /// <summary>The level for one handler's failure.</summary>
    public static LogLevel LevelOf(Exception exception) =>
        IsExpected(exception) ? LogLevel.Warning : LogLevel.Error;

    /// <summary>The level for a delivery that has failed for the given number of times.</summary>
    public static LogLevel LevelOf(Exception exception, int attempts) =>
        attempts > ExpectedAttempts ? LogLevel.Error : LevelOf(exception);

    // The event bus reports the failures of all handlers together; one real error is enough.
    private static bool IsExpected(Exception exception) =>
        exception is AggregateException all
            ? all.InnerExceptions.All(IsExpected)
            : exception is NotProjectedYetException or ConcurrencyException;
}
