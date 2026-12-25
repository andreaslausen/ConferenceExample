using System.Reflection;
using ConferenceExample.EventStore;

namespace ConferenceExample.ContractTests;

/// <summary>All integration event contracts of all bounded contexts, both sides.</summary>
internal static class Contracts
{
    private static readonly (string Context, Assembly Assembly)[] Contexts =
    [
        ("Conference", typeof(Conference.Persistence.ConferenceRepository).Assembly),
        ("Speaker", typeof(Speaker.Persistence.SpeakerRepository).Assembly),
        ("Talk", typeof(Talk.Persistence.TalkRepository).Assembly),
    ];

    public static IReadOnlyList<Contract> Published { get; } = Find("Published");

    public static IReadOnlyList<Contract> Consumed { get; } = Find("Consumed");

    private static List<Contract> Find(string side) =>
        [
            .. Contexts.SelectMany(context =>
                context
                    .Assembly.GetTypes()
                    .Where(t =>
                        t.IsAssignableTo(typeof(IIntegrationEvent))
                        && t.Namespace!.EndsWith(
                            $".IntegrationEvents.{side}",
                            StringComparison.Ordinal
                        )
                    )
                    .Select(t => new Contract(
                        context.Context,
                        t,
                        (string)t.GetProperty(nameof(IIntegrationEvent.EventType))!.GetValue(null)!
                    ))
            ),
        ];
}
