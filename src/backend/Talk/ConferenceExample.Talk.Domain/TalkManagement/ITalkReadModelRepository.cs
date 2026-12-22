using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.ValueObjects;

namespace ConferenceExample.Talk.Domain.TalkManagement;

public interface ITalkReadModelRepository
{
    /// <summary>
    /// Returns the talk, or <c>Error.NotFound</c> when no such talk has been projected.
    /// </summary>
    Task<Result<TalkReadModel>> GetById(TalkId talkId);

    Task<(IReadOnlyList<TalkReadModel> Items, int TotalCount)> GetBySpeakerId(
        SpeakerId speakerId,
        PageRequest pageRequest
    );

    /// <summary>
    /// The talks the speaker was invited to co-speak and has not answered yet, not paged (at most
    /// a few per talk, and few talks at a time).
    /// </summary>
    Task<IReadOnlyList<TalkReadModel>> GetInvitedTo(SpeakerId speakerId);

    /// <summary>
    /// The ids of all talks the speaker owns or co-speaks, not paged.
    /// </summary>
    Task<IReadOnlyList<TalkId>> GetTalkIdsBySpeakerId(SpeakerId speakerId);
}
