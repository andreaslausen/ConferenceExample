using ConferenceExample.Talk.Domain.TalkManagement;

namespace ConferenceExample.Talk.Domain.ConferenceManagement;

/// <summary>
/// Whether a talk is part of a conference's published program, replicated from the Conference BC:
/// the conference's publication of its program and the decision that accepted the talk.
///
/// A published program shows the talk as it was accepted, and the conference deliberately does not
/// follow later edits (see <c>Talk.SubmitToConference</c>). So once a talk is in a published
/// program, the speaker may neither edit nor delete it. Command handlers use this to refuse that;
/// it is deliberately not named <c>*ReadModelRepository</c> (see <c>ISpeakerReplica</c>).
/// </summary>
public interface IPublishedProgramReplica
{
    /// <summary>
    /// Whether the talk was accepted by a conference whose program has been published.
    /// </summary>
    Task<bool> IsInPublishedProgram(TalkId talkId);
}
