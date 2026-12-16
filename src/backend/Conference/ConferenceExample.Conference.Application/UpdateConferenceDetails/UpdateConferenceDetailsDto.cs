using System.ComponentModel.DataAnnotations;

namespace ConferenceExample.Conference.Application.UpdateConferenceDetails;

public class UpdateConferenceDetailsDto
{
    public required string Name { get; init; }
    public DateTimeOffset? Start { get; init; }
    public DateTimeOffset? End { get; init; }
    public string? LocationName { get; init; }
    public string? Street { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
    public string? Country { get; init; }

    [MaxLength(4000)]
    public string? Description { get; init; }

    [MaxLength(2048)]
    public string? Website { get; init; }

    [MaxLength(4000)]
    public string? SpeakerNotes { get; init; }

    public DateTimeOffset? SubmissionDeadline { get; init; }
}
