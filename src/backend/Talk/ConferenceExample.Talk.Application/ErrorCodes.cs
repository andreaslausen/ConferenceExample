namespace ConferenceExample.Talk.Application;

/// <summary>
/// Stable identifiers of failures the UI tells apart (sent as the <c>errorCode</c> of the
/// problem). The frontend maps them to texts; never change a value that has been released.
/// </summary>
internal static class ErrorCodes
{
    public const string SpeakerProfileRequired = "speaker-profile-required";
    public const string TalkInPublishedProgram = "talk-in-published-program";
    public const string ConferenceNotAcceptingSubmissions = "conference-not-accepting-submissions";
    public const string SubmissionAccepted = "submission-accepted";
    public const string SubmissionNotConfirmed = "submission-not-confirmed";
    public const string CoSpeakerProfileNotFound = "co-speaker-profile-not-found";
}
