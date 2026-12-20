namespace ConferenceExample.Conference.Application.RejectTalk;

/// <summary>
/// The optional body of a rejection. A request without a body rejects without a reason.
/// </summary>
public class RejectTalkDto
{
    /// <summary>
    /// Why the talk is rejected, shown to the speaker. Optional, at most 1000 characters; white
    /// space around it is dropped and a blank text counts as none.
    /// </summary>
    public string? Reason { get; init; }
}
