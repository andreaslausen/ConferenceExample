using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;

namespace ConferenceExample.Talk.Application;

/// <summary>
/// The owner-only check shared by the talk command handlers.
/// </summary>
internal static class TalkOwnership
{
    /// <summary>
    /// Returns <c>null</c> if <paramref name="speakerId"/> owns <paramref name="talk"/>; otherwise the
    /// error to report. A speaker who has no access to the talk at all gets 404, not 403: talks aren't
    /// listed publicly, so revealing that a talk exists but belongs to someone else would leak
    /// information an outsider shouldn't have (same rule as <c>GetTalkById</c>). A co-speaker
    /// already knows the talk and may read it, so for them 403 is the honest answer — they just
    /// may not change it.
    /// </summary>
    public static Error? CheckOwner(
        Domain.TalkManagement.Talk talk,
        SpeakerId speakerId,
        string action
    )
    {
        if (talk.SpeakerId == speakerId)
        {
            return null;
        }

        return talk.CoSpeakerIds.Contains(speakerId)
            ? Error.Forbidden(
                $"Speaker {speakerId.Value} is not authorized to {action} talk {talk.Id.Value}."
            )
            : Error.NotFound($"Talk with id {talk.Id.Value} not found.");
    }
}
