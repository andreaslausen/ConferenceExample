using ConferenceExample.Conference.Persistence.EventSubscriptions;
using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Persistence.EventSubscriptions;
using ConferenceExample.Talk.Persistence.EventSubscriptions;
using Assembly = System.Reflection.Assembly;

namespace ConferenceExample.ArchitectureTests;

/// <summary>
/// Domain events are a bounded context's private persistence contract; contexts hear of each other
/// through integration events only. The rules run the subscriptions against a bus that records what
/// is subscribed to. That a context does not reference another one's assemblies is covered by the
/// dependency rules.
/// </summary>
public class IntegrationEventRules : ArchitectureTest
{
    private sealed record Context(
        string Name,
        Assembly Domain,
        Assembly Persistence,
        Action<IEventBus> SubscribeDomainEvents,
        Action<IIntegrationEventBus> SubscribeIntegrationEvents
    );

    // Subscribing only registers callbacks, so no service is ever resolved here.
    private static readonly Context[] Contexts =
    [
        new(
            "Conference",
            ConferenceDomain,
            ConferencePersistence,
            bus => ConferenceEventSubscriptions.Subscribe(bus, null!),
            bus => ConferenceIntegrationEventSubscriptions.Subscribe(bus, null!)
        ),
        new(
            "Speaker",
            SpeakerDomain,
            SpeakerPersistence,
            bus => SpeakerEventSubscriptions.Subscribe(bus, null!),
            _ => { }
        ),
        new(
            "Talk",
            TalkDomain,
            TalkPersistence,
            bus => TalkEventSubscriptions.Subscribe(bus, null!),
            bus => TalkIntegrationEventSubscriptions.Subscribe(bus, null!)
        ),
    ];

    [Fact]
    public void DomainEventSubscriptions_ShouldOnlySubscribeToOwnDomainEvents()
    {
        foreach (var context in Contexts)
        {
            var ownEvents = context
                .Domain.GetTypes()
                .Where(t => t.GetInterfaces().Any(i => i.Name == "IDomainEvent"))
                .Select(t => t.Name)
                .ToHashSet();

            var bus = new RecordingBus();
            context.SubscribeDomainEvents(bus);

            Assert.NotEmpty(bus.EventTypes);
            var foreign = bus.EventTypes.Where(type => !ownEvents.Contains(type)).ToList();
            Assert.True(
                foreign.Count == 0,
                $"{context.Name} subscribes to domain events that are not its own: {string.Join(", ", foreign)}"
            );
        }
    }

    [Fact]
    public void IntegrationEventSubscriptions_ShouldOnlySubscribeToOtherContexts()
    {
        foreach (var context in Contexts)
        {
            var publishedByOthers = Contexts
                .Where(other => other != context)
                .SelectMany(other => PublishedEventTypes(other.Persistence))
                .ToHashSet();

            var bus = new RecordingBus();
            context.SubscribeIntegrationEvents(bus);

            var unknown = bus.EventTypes.Where(type => !publishedByOthers.Contains(type)).ToList();
            Assert.True(
                unknown.Count == 0,
                $"{context.Name} subscribes to integration events no other context publishes: {string.Join(", ", unknown)}"
            );
        }
    }

    private static IEnumerable<string> PublishedEventTypes(Assembly persistence) =>
        persistence
            .GetTypes()
            .Where(t =>
                t.IsAssignableTo(typeof(IIntegrationEvent))
                && t.Namespace!.EndsWith(".IntegrationEvents.Published", StringComparison.Ordinal)
            )
            .Select(t =>
                (string)t.GetProperty(nameof(IIntegrationEvent.EventType))!.GetValue(null)!
            );

    private sealed class RecordingBus : IIntegrationEventBus
    {
        public List<string> EventTypes { get; } = [];

        public void Subscribe(string eventType, Func<StoredEvent, Task> handler) =>
            EventTypes.Add(eventType);

        public Task Dispatch(
            StoredEvent storedEvent,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();
    }
}
