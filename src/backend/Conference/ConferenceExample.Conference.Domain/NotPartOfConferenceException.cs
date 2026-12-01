namespace ConferenceExample.Conference.Domain;

/// <summary>
/// A room, talk or talk type that was addressed does not belong to the conference. The caller
/// broke the aggregate's contract, so this is an exception rather than a <c>Result</c>.
/// </summary>
public class NotPartOfConferenceException : Exception
{
    public NotPartOfConferenceException(string message)
        : base(message) { }

    public NotPartOfConferenceException(string message, Exception innerException)
        : base(message, innerException) { }
}
