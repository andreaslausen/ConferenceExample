namespace ConferenceExample.Conference.Domain;

/// <summary>
/// An expected, non-exceptional failure outcome of an operation (as opposed to a violated
/// business invariant, which is still signalled by a <see cref="DomainException"/>).
/// </summary>
public sealed record Error(ErrorType Type, string Message)
{
    public static Error NotFound(string message) => new(ErrorType.NotFound, message);

    public static Error Forbidden(string message) => new(ErrorType.Forbidden, message);

    public static Error Conflict(string message) => new(ErrorType.Conflict, message);
}
