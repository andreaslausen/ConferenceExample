using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Domain.TalkManagement;

/// <summary>
/// Narrows and orders the organizer's list of submissions.
/// </summary>
/// <param name="Status">Only talks with this status.</param>
/// <param name="MinRating">Only talks rated with at least this rating (unrated talks are left out).</param>
/// <param name="SortByRating">The best rated first, unrated talks last; else in submission order.</param>
public record ConferenceTalkFilter(
    TalkStatus? Status = null,
    ReviewRating? MinRating = null,
    bool SortByRating = false
);
