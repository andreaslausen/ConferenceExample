using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.SearchSpeakers;

public interface ISearchSpeakersQueryHandler
{
    Task<Result<(IReadOnlyList<SearchSpeakersDto> Items, int TotalCount)>> Handle(
        SearchSpeakersQuery query
    );
}
