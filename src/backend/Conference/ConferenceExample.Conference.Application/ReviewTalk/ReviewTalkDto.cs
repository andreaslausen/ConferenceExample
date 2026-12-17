namespace ConferenceExample.Conference.Application.ReviewTalk;

/// <summary>
/// The organizer's internal review of a submission. It replaces the previous review as a whole:
/// a request with neither rating nor comment takes the review back.
/// </summary>
public class ReviewTalkDto
{
    /// <summary>The rating from 1 to 5 stars. Optional.</summary>
    public int? Rating { get; init; }

    /// <summary>
    /// The internal comment, at most 2000 characters; white space around it is dropped and a
    /// blank text counts as none. Optional. Never shown to the speaker.
    /// </summary>
    public string? Comment { get; init; }
}
