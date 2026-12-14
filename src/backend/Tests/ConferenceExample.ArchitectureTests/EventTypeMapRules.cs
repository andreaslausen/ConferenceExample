using System.Reflection;

namespace ConferenceExample.ArchitectureTests;

/// <summary>
/// Every repository deserializes stored events through an <c>EventTypeMap</c>. An event that is
/// missing there is saved just fine but makes the aggregate unloadable afterwards, so each
/// <c>IDomainEvent</c> implementation must be registered in the map of its bounded context.
/// </summary>
public class EventTypeMapRules : ArchitectureTest
{
    [Fact]
    public void ConferenceEvents_ShouldAllBeRegisteredInTheEventTypeMap() =>
        AssertAllEventsAreRegistered(
            ConferenceDomain,
            typeof(Conference.Persistence.ConferenceRepository)
        );

    [Fact]
    public void SpeakerEvents_ShouldAllBeRegisteredInTheEventTypeMap() =>
        AssertAllEventsAreRegistered(SpeakerDomain, typeof(Speaker.Persistence.SpeakerRepository));

    [Fact]
    public void TalkEvents_ShouldAllBeRegisteredInTheEventTypeMap() =>
        AssertAllEventsAreRegistered(TalkDomain, typeof(Talk.Persistence.TalkRepository));

    private static void AssertAllEventsAreRegistered(Assembly domainAssembly, Type repositoryType)
    {
        var eventTypes = domainAssembly
            .GetTypes()
            .Where(t =>
                t is { IsClass: true, IsAbstract: false }
                && t.GetInterfaces().Any(i => i.Name == "IDomainEvent")
            )
            .ToList();
        Assert.NotEmpty(eventTypes);

        var eventTypeMap =
            (IReadOnlyDictionary<string, Type>)
                repositoryType
                    .GetField("EventTypeMap", BindingFlags.NonPublic | BindingFlags.Static)!
                    .GetValue(null)!;

        var missing = eventTypes
            .Where(t => !eventTypeMap.TryGetValue(t.Name, out var registered) || registered != t)
            .Select(t => t.Name)
            .Order()
            .ToList();

        Assert.True(
            missing.Count == 0,
            $"{repositoryType.Name}.EventTypeMap is missing: {string.Join(", ", missing)}"
        );
    }
}
