namespace ConferenceExample.Speaker.Domain.ValueObjects;

public record PageRequest
{
    // Smaller than in the other contexts: the speaker search is a typeahead, not a bulk listing.
    public const int MaxPageSize = 20;

    public PageRequest(int page, int pageSize)
    {
        if (page < 1)
        {
            throw new ArgumentException("Page must be greater than or equal to 1.", nameof(page));
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new ArgumentException(
                $"PageSize must be between 1 and {MaxPageSize}.",
                nameof(pageSize)
            );
        }

        Page = page;
        PageSize = pageSize;
    }

    public int Page { get; }
    public int PageSize { get; }
    public int Skip => (Page - 1) * PageSize;
}
