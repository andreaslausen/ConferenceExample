namespace ConferenceExample.Authentication;

public interface IAuthenticationService
{
    Task<AuthenticationResult> Register(
        string email,
        string password,
        UserRole role,
        string? invitationCode = null
    );
    Task<AuthenticationResult> Login(string email, string password);
}

/// <param name="Forbidden">The request is understood but not allowed (as opposed to invalid).</param>
/// <param name="ErrorCode">One of <see cref="AuthenticationErrorCodes"/> when the request failed.</param>
public record AuthenticationResult(
    bool Success,
    string? Token,
    string? ErrorMessage,
    bool Forbidden = false,
    string? ErrorCode = null
);
