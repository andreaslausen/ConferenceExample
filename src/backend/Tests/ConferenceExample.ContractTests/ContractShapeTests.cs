using System.Reflection;
using System.Text.RegularExpressions;
using ConferenceExample.EventStore;

namespace ConferenceExample.ContractTests;

/// <summary>
/// Compares the two sides of every integration event field by field: what a consumer declares, its
/// publisher must have. The tests find the contracts by reflection, so a new one is covered without
/// being listed anywhere.
/// </summary>
public partial class ContractShapeTests
{
    private static readonly NullabilityInfoContext Nullability = new();

    [Fact]
    public void EveryConsumedEvent_HasExactlyOnePublisherInAnotherContext()
    {
        Assert.All(Contracts.Consumed, consumed =>
        {
            var publisher = Assert.Single(Contracts.Published, published =>
                published.EventType == consumed.EventType
            );
            Assert.NotEqual(consumed.Context, publisher.Context);
        });
    }

    [Fact]
    public void EveryPublishedEvent_IsConsumed()
    {
        Assert.All(Contracts.Published, published =>
            Assert.Contains(Contracts.Consumed, consumed =>
                consumed.EventType == published.EventType
            )
        );
    }

    [Fact]
    public void EveryEventType_NamesItsPublisherAndAVersion()
    {
        Assert.All(Contracts.Published, published =>
        {
            Assert.Matches(EventTypePattern(), published.EventType);
            Assert.StartsWith(published.Context.ToLowerInvariant() + ".", published.EventType);
        });
    }

    [Fact]
    public void EveryConsumedField_IsPublishedWithTheSameTypeAndNeverMissing()
    {
        var broken = new List<string>();

        foreach (var consumed in Contracts.Consumed)
        {
            var publisher = Contracts.Published.Single(p => p.EventType == consumed.EventType);

            foreach (var expected in consumed.Type.GetProperties(Instance))
            {
                var field = $"{consumed.Context} reads {consumed.EventType}.{expected.Name}";
                var actual = publisher.Type.GetProperty(expected.Name, Instance);

                if (actual is null)
                    broken.Add($"{field}: not published");
                else if (actual.PropertyType != expected.PropertyType)
                    broken.Add($"{field}: published as {actual.PropertyType.Name}");
                else if (MayBeNull(actual) && !MayBeNull(expected))
                    broken.Add($"{field}: may be published as null");
            }
        }

        Assert.Empty(broken);
    }

    private const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;

    private static bool MayBeNull(PropertyInfo property) =>
        Nullability.Create(property).ReadState != NullabilityState.NotNull;

    [GeneratedRegex(@"^[a-z]+\.[a-z]+(-[a-z]+)*\.v[1-9][0-9]*$")]
    private static partial Regex EventTypePattern();
}
