using System.ComponentModel.DataAnnotations;

namespace ConferenceExample.Conference.Application.GetConferenceById;

public class GetConferenceByIdDto
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    public required string Name { get; init; }

    public DateTimeOffset? StartDate { get; init; }

    public DateTimeOffset? EndDate { get; init; }

    public string? LocationName { get; init; }

    public string? Street { get; init; }

    public string? City { get; init; }

    public string? State { get; init; }

    public string? PostalCode { get; init; }

    public string? Country { get; init; }

    public string? Description { get; init; }

    public string? Website { get; init; }

    public string? SpeakerNotes { get; init; }

    public DateTimeOffset? SubmissionDeadline { get; init; }

    [Required]
    public required Guid OrganizerId { get; init; }

    [Required]
    public required string Status { get; init; }

    [Required]
    public required int TalkTypesCount { get; init; }

    [Required]
    public required int TalksCount { get; init; }

    [Required]
    public required int AcceptedTalksCount { get; init; }

    [Required]
    public required int UnscheduledAcceptedTalksCount { get; init; }
}
