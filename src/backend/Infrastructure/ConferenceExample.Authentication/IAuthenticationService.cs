namespace ConferenceExample.Authentication;

public interface IAuthenticationService
{
    Task<AuthenticationResult> Register(string email, string password, UserRole role);
    Task<AuthenticationResult> Login(string email, string password);
}

/// <param name="ErrorCode">One of <see cref="AuthenticationErrorCodes"/> when the request failed.</param>
public record AuthenticationResult(
    bool Success,
    string? Token,
    string? ErrorMessage,
    string? ErrorCode = null
);
