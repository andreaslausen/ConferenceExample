using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Application.GetConferenceTalks;

/// <param name="Status">Only talks with this status (<c>TalkStatus</c> name), if given.</param>
/// <param name="MinRating">Only talks rated with at least this many stars, if given.</param>
/// <param name="Sort">
/// <see cref="GetConferenceTalksQuery.SortByRating"/> for the best rated first (unrated last),
/// else the order they were submitted in.
/// </param>
public record GetConferenceTalksQuery(
    Guid ConferenceId,
    PageRequest PageRequest,
    string? Status = null,
    int? MinRating = null,
    string? Sort = null
)
{
    public const string SortByRating = "rating";
}
