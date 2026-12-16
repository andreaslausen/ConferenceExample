using ConferenceExample.Speaker.Domain;

namespace ConferenceExample.Speaker.Application.SearchSpeakers;

public interface ISearchSpeakersQueryHandler
    : IHandler<
        SearchSpeakersQuery,
        Result<(IReadOnlyList<SearchSpeakersDto> Items, int TotalCount)>
    >;
