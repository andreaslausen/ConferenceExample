namespace ConferenceExample.Conference.Domain.ValueObjects;

/// <summary>
/// The address of a conference's web site: an absolute http or https URL.
/// </summary>
public record Website
{
    public Website(string value)
    {
        if (
            !Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        )
        {
            throw new ArgumentException(
                "The website must be an absolute http or https URL.",
                nameof(value)
            );
        }

        Value = value;
    }

    public string Value { get; }
}
