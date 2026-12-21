using ConferenceExample.Talk.Domain.SpeakerManagement;

namespace ConferenceExample.Talk.Domain.TalkManagement;

/// <summary>
/// When a speaker last looked at their talks (projected from
/// <c>TalkSeenBySpeakerEvent</c>), for the queries that tell what is new to them.
/// </summary>
public interface ITalkSeenReadModelRepository
{
    /// <summary>
    /// The moment the speaker last saw each of the talks, keyed by talk id. Talks the speaker has
    /// never looked at are missing.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetSeenAt(
        SpeakerId speakerId,
        IReadOnlyCollection<TalkId> talkIds
    );
}
