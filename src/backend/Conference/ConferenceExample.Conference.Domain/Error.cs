namespace ConferenceExample.Conference.Domain;

/// <summary>
/// An expected, non-exceptional failure outcome of an operation (as opposed to a violated
/// business invariant, which is still signalled by a <see cref="DomainException"/>).
/// </summary>
/// <param name="Code">
/// A stable, machine-readable identifier of the failure (e.g. <c>conference-name-taken</c>) for
/// clients that need to tell it apart from other failures of the same type; the message is for
/// people and may change.
/// </param>
public sealed record Error(ErrorType Type, string Message, string? Code = null)
{
    public static Error NotFound(string message, string? code = null) =>
        new(ErrorType.NotFound, message, code);

    public static Error Forbidden(string message, string? code = null) =>
        new(ErrorType.Forbidden, message, code);

    public static Error Conflict(string message, string? code = null) =>
        new(ErrorType.Conflict, message, code);
}
