using ConferenceExample.Speaker.Domain.ValueObjects;

namespace ConferenceExample.Speaker.Application.SearchSpeakers;

public record SearchSpeakersQuery(SearchTerm Term, PageRequest PageRequest);
