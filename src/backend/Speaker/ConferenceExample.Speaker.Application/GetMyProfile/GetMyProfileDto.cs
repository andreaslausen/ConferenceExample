namespace ConferenceExample.Speaker.Application.GetMyProfile;

public record GetMyProfileDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Biography,
    string? Company,
    string? Website,
    IReadOnlyList<string> Links
);
