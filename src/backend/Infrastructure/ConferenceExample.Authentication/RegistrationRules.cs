using System.Net.Mail;

namespace ConferenceExample.Authentication;

/// <summary>
/// What a registration must look like before an account is created. Format checks only: whether
/// the address really exists is not verified.
/// </summary>
public static class RegistrationRules
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;
    public const int MaxEmailLength = 254;

    /// <summary>The reason the input is refused, or <c>null</c> when it is acceptable.</summary>
    public static RegistrationRefusal? Validate(string? email, string? password) =>
        ValidateEmail(email) ?? ValidatePassword(password);

    /// <summary>
    /// A single address of the form <c>name@domain.tld</c>: no display name, no surrounding white
    /// space, a domain with at least one dot.
    /// </summary>
    public static RegistrationRefusal? ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new(AuthenticationErrorCodes.EmailRequired, "The email address is required.");
        }

        if (
            email.Length > MaxEmailLength
            || !MailAddress.TryCreate(email, out var address)
            || address.Address != email
            || !address.Host.Contains('.')
            || address.Host.StartsWith('.')
            || address.Host.EndsWith('.')
        )
        {
            return new(AuthenticationErrorCodes.EmailInvalid, "The email address is not valid.");
        }

        return null;
    }

    /// <summary>
    /// At least <see cref="MinPasswordLength"/> characters, containing a letter and a digit.
    /// </summary>
    public static RegistrationRefusal? ValidatePassword(string? password)
    {
        if (
            password is null
            || password.Length < MinPasswordLength
            || !password.Any(char.IsLetter)
            || !password.Any(char.IsDigit)
        )
        {
            return new(
                AuthenticationErrorCodes.PasswordTooWeak,
                $"The password must have at least {MinPasswordLength} characters and contain a letter and a digit."
            );
        }

        if (password.Length > MaxPasswordLength)
        {
            return new(
                AuthenticationErrorCodes.PasswordTooLong,
                $"The password must have a maximum of {MaxPasswordLength} characters."
            );
        }

        return null;
    }
}

/// <summary>Why a registration is refused: a stable code and the English message.</summary>
public sealed record RegistrationRefusal(string Code, string Message);
