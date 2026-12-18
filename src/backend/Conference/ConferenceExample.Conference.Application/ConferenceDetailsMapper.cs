using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;

namespace ConferenceExample.Conference.Application;

/// <summary>
/// Maps the optional conference details of a command (dates, venue, address, description, website, speaker notes) to domain value
/// objects. Blank strings count as "not provided".
/// </summary>
internal static class ConferenceDetailsMapper
{
    public static Time? ToTime(DateTimeOffset? start, DateTimeOffset? end)
    {
        if (start is null && end is null)
        {
            return null;
        }

        if (start is null || end is null)
        {
            throw new ArgumentException(
                "Start and end must be provided together or not at all.",
                nameof(start)
            );
        }

        return new Time(start.Value, end.Value);
    }

    public static Location ToLocation(
        string? locationName,
        string? street,
        string? city,
        string? state,
        string? postalCode,
        string? country
    ) =>
        new(
            string.IsNullOrWhiteSpace(locationName) ? null : new Text(locationName),
            new Address(
                NullIfBlank(street),
                NullIfBlank(city),
                NullIfBlank(state),
                NullIfBlank(postalCode),
                NullIfBlank(country)
            )
        );

    public static Text? ToText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new Text(value.Trim());

    public static Website? ToWebsite(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new Website(value.Trim());

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
