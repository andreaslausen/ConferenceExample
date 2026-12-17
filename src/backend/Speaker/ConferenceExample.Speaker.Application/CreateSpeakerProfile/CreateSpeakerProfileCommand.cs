namespace ConferenceExample.Speaker.Application.CreateSpeakerProfile;

public record CreateSpeakerProfileCommand(
    string FirstName,
    string LastName,
    string Biography,
    string? Company = null,
    string? Website = null,
    IReadOnlyList<string>? Links = null
);
