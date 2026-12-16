namespace ConferenceExample.Conference.Domain.TalkManagement;

/// <summary>
/// Why a conference turned a submission away. The event carries it by name next to the English
/// explanation, so the speaker's side can present a message of its own instead of the raw text.
/// </summary>
public enum SubmissionRejectionReason
{
    /// <summary>The conference does not exist.</summary>
    ConferenceNotFound = 0,

    /// <summary>The conference is not in its call for speakers.</summary>
    NotAcceptingSubmissions = 1,

    /// <summary>The conference does not offer the requested talk type.</summary>
    TalkTypeNotOffered = 2,

    /// <summary>The talk is already part of the conference.</summary>
    AlreadySubmitted = 3,

    /// <summary>The conference's submission deadline has passed.</summary>
    SubmissionDeadlinePassed = 4,
}
