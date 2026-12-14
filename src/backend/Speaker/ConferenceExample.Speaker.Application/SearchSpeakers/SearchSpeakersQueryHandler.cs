using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;

namespace ConferenceExample.Speaker.Application.SearchSpeakers;

public class SearchSpeakersQueryHandler(
    ISpeakerReadModelRepository speakerReadModelRepository,
    ICurrentUserService currentUserService
) : ISearchSpeakersQueryHandler
{
    public async Task<Result<(IReadOnlyList<SearchSpeakersDto> Items, int TotalCount)>> Handle(
        SearchSpeakersQuery query
    )
    {
        // The searcher is not offered as their own co-speaker.
        var userId = new UserId(new GuidV7(currentUserService.GetCurrentUserId()));

        var (speakers, totalCount) = await speakerReadModelRepository.Search(
            query.Term,
            userId,
            query.PageRequest
        );

        IReadOnlyList<SearchSpeakersDto> items = speakers
            .Select(s => new SearchSpeakersDto(s.Id, s.FirstName, s.LastName))
            .ToList();

        return (items, totalCount);
    }
}
