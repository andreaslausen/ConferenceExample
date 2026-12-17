namespace ConferenceExample.Conference.Domain.ValueObjects;

/// <summary>
/// The organizer's internal rating of a submission, from <see cref="MinValue"/> to
/// <see cref="MaxValue"/> stars.
/// </summary>
public record ReviewRating
{
    public const int MinValue = 1;
    public const int MaxValue = 5;

    public ReviewRating(int value)
    {
        if (value is < MinValue or > MaxValue)
        {
            throw new ArgumentException(
                $"The rating must be between {MinValue} and {MaxValue}.",
                nameof(value)
            );
        }

        Value = value;
    }

    public int Value { get; }

    /// <summary>The rating as a client sent it; <c>null</c> means no rating.</summary>
    public static ReviewRating? FromOptional(int? value) =>
        value is { } rating ? new ReviewRating(rating) : null;
}
