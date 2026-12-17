using ConferenceExample.Talk.Domain.TalkManagement;

namespace ConferenceExample.Talk.Domain.ConferenceManagement;

/// <summary>
/// What became of a talk's submission to one conference, replicated from the Conference BC's
/// answers: received, accepted, rejected or turned away. The outcome is the conference's decision,
/// not part of the <c>Talk</c> aggregate, so a command handler that depends on it (withdrawing a
/// submission) asks this instead of reading the submission read model. Deliberately not named
/// <c>*ReadModelRepository</c> (see <c>ISpeakerReplica</c>).
/// </summary>
public interface ISubmissionOutcomeReplica
{
    /// <summary>
    /// The submission's status, or <c>null</c> if the talk has no submission to that conference
    /// (never made, or withdrawn).
    /// </summary>
    Task<SubmissionStatus?> GetStatus(TalkId talkId, ConferenceId conferenceId);
}
