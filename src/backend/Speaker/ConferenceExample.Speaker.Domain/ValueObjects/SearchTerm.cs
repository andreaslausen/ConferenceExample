namespace ConferenceExample.Speaker.Domain.ValueObjects;

/// <summary>
/// What a speaker types into the speaker search. It must be at least
/// <see cref="MinLength"/> characters long (after trimming), so the search can't be used to list
/// every speaker. It is split into whitespace-separated <see cref="Tokens"/>; a speaker matches
/// when every token is contained in their first or last name, ignoring case.
/// </summary>
public record SearchTerm
{
    public const int MinLength = 3;

    public SearchTerm(string value)
    {
        var normalized = string.Join(
            ' ',
            (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );

        if (normalized.Length < MinLength)
        {
            throw new ArgumentException(
                $"The search term must have at least {MinLength} characters.",
                nameof(value)
            );
        }

        Value = normalized;
    }

    public string Value { get; }

    public IReadOnlyList<string> Tokens => Value.Split(' ');
}
