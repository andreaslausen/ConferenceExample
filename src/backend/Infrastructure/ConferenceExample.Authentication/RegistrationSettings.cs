namespace ConferenceExample.Authentication;

/// <summary>
/// Bound from the <c>Registration</c> configuration section. There is deliberately no default
/// code: a deployment that configures none does not let anyone register as an organizer.
/// </summary>
public class RegistrationSettings
{
    public const string SectionName = "Registration";

    /// <summary>
    /// The invitation code a visitor has to present to register as an organizer. Empty or missing
    /// means that registering as an organizer is disabled.
    /// </summary>
    public string? OrganizerInvitationCode { get; set; }
}
