namespace ConferenceExample.Conference.Domain.TalkManagement;

/// <summary>
/// Tells one submission of a talk from the next: the version of the talk's event that submitted it,
/// so a later submission has a higher one. The conference answers each submission once and names it
/// in the answer.
/// </summary>
public record SubmissionVersion(long Value);
