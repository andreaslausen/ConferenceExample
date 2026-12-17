namespace ConferenceExample.Speaker.Application.GetSpeakerById;

public record GetSpeakerByIdDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Biography,
    string? Company,
    string? Website,
    IReadOnlyList<string> Links
);
