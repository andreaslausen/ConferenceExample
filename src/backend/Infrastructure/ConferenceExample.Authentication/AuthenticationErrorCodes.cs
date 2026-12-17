namespace ConferenceExample.Authentication;

/// <summary>
/// Stable identifiers of the ways registration and login can be refused (sent as the
/// <c>errorCode</c> of the error response). The frontend maps them to texts; never change a value
/// that has been released.
/// </summary>
public static class AuthenticationErrorCodes
{
    public const string OrganizerRegistrationDisabled = "organizer-registration-disabled";
    public const string InvitationCodeRequired = "invitation-code-required";
    public const string InvitationCodeInvalid = "invitation-code-invalid";
    public const string EmailRequired = "email-required";
    public const string EmailInvalid = "email-invalid";
    public const string PasswordTooWeak = "password-too-weak";
    public const string PasswordTooLong = "password-too-long";
    public const string EmailAlreadyRegistered = "email-already-registered";
    public const string InvalidCredentials = "invalid-credentials";
}
