using System.Reflection;
using ArchUnitNET.xUnit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ConferenceExample.ArchitectureTests;

public class HandlerRules : ArchitectureTest
{
    [Fact]
    public void Handlers_ShouldNotCallMethodsOfOtherHandlers()
    {
        var handlers = Types()
            .That()
            .HaveNameEndingWith("Handler")
            .And()
            .ResideInAssembly(
                ConferenceApplication,
                SpeakerApplication,
                TalkApplication,
                ConferencePersistence,
                SpeakerPersistence,
                TalkPersistence
            );

        MethodMembers()
            .That()
            .AreDeclaredIn(handlers)
            .Should()
            .NotCallAny(MethodMembers().That().ArePublic().And().AreDeclaredIn(handlers))
            .Because(
                "Handlers are independent units of behavior. "
                    + "Orchestration belongs in services, not handlers."
            )
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    /// <summary>
    /// A handler is as small as it gets: one interface per handler, one public method named
    /// <c>Handle</c>. Command handlers handle one command, query handlers one query, event
    /// handlers one event — a handler that reacts to several events (or answers several
    /// commands) is split into one handler per event.
    /// </summary>
    [Fact]
    public void Handlers_ShouldImplementOwnInterfaceWithSingleHandleMethod()
    {
        var violations = new List<string>();

        foreach (var type in HandlerAssemblies.SelectMany(a => a.GetTypes()))
        {
            if (!IsHandlerClass(type))
                continue;

            var interfaceName = "I" + type.Name;
            var handlerInterface = type.GetInterfaces()
                .SingleOrDefault(i => i.Name == interfaceName);
            if (handlerInterface is null)
            {
                violations.Add($"{type.FullName} does not implement {interfaceName}");
                continue;
            }

            var classMethods = PublicMethods(type);
            if (classMethods is not ["Handle"])
            {
                violations.Add(
                    $"{type.FullName} declares public methods [{string.Join(", ", classMethods)}], expected exactly [Handle]"
                );
            }

            var interfaceMethods = PublicMethods(handlerInterface);
            if (interfaceMethods is not ["Handle"])
            {
                violations.Add(
                    $"{handlerInterface.FullName} declares [{string.Join(", ", interfaceMethods)}], expected exactly [Handle]"
                );
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Event handlers live in the Persistence projects. Every one of them must be a
    /// <c>*EventHandler</c> named after the event it handles, so that none grows into a
    /// catch-all class again.
    /// </summary>
    [Fact]
    public void EventHandlers_ShouldBeFound()
    {
        var eventHandlers = HandlerAssemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => IsHandlerClass(t) && t.Name.EndsWith("EventHandler"))
            .ToList();

        Assert.NotEmpty(eventHandlers);
    }

    private IEnumerable<Assembly> HandlerAssemblies =>
        [
            ConferenceApplication,
            SpeakerApplication,
            TalkApplication,
            ConferencePersistence,
            SpeakerPersistence,
            TalkPersistence,
        ];

    private static bool IsHandlerClass(Type type) =>
        type is { IsClass: true, IsAbstract: false }
        && !type.IsNested
        && type.Name.EndsWith("Handler");

    private static string[] PublicMethods(Type type) =>
        type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => m.Name)
            .Order()
            .ToArray();
}
