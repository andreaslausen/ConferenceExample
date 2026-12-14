using ConferenceExample.Speaker.Domain.ValueObjects;

namespace ConferenceExample.Speaker.Domain.SpeakerManagement;

/// <summary>
/// Query API for the speaker projection, returning the domain-shaped <see cref="SpeakerReadModel"/>.
/// Used by application query handlers (e.g. <c>GetSpeakerByIdQueryHandler</c>,
/// <c>GetMyProfileQueryHandler</c>) to serve reads.
///
/// Command handlers must not depend on this — see <see cref="ISpeakerLookup"/> for the identity
/// index they use instead, and the <c>EventSourcingRules</c> architecture test that enforces this
/// separation.
/// </summary>
public interface ISpeakerReadModelRepository
{
    /// <summary>
    /// Returns the speaker profile, or <c>Error.NotFound</c> when no such profile has been projected.
    /// </summary>
    Task<Result<SpeakerReadModel>> GetById(SpeakerId speakerId);

    /// <summary>
    /// Returns the profile owned by the account, or <c>Error.NotFound</c> when the account has none.
    /// </summary>
    Task<Result<SpeakerReadModel>> GetByUserId(UserId userId);

    /// <summary>
    /// Speakers whose first or last name matches the term, ordered by last then first name —
    /// except the one belonging to <paramref name="excludedUserId"/> (the searcher themselves).
    /// </summary>
    Task<(IReadOnlyList<SpeakerSearchResult> Items, int TotalCount)> Search(
        SearchTerm term,
        UserId excludedUserId,
        PageRequest pageRequest
    );
}
