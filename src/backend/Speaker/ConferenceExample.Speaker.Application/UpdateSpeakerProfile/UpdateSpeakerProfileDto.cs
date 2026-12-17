namespace ConferenceExample.Speaker.Application.UpdateSpeakerProfile;

public record UpdateSpeakerProfileDto(
    string FirstName,
    string LastName,
    string Biography,
    string? Company = null,
    string? Website = null,
    IReadOnlyList<string>? Links = null
);
