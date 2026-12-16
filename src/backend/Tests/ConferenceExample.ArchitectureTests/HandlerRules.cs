using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Fluent.Conditions;
using ArchUnitNET.xUnit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ConferenceExample.ArchitectureTests;

/// <summary>
/// A handler is as small as it gets: one interface per handler, one public method named
/// <c>Handle</c>. Command handlers handle one command, query handlers one query, event
/// handlers one event — a handler that reacts to several events (or answers several
/// commands) is split into one handler per event. The single <c>Handle</c> method is
/// prescribed by <c>IHandler</c>, which every handler interface extends.
/// </summary>
public class HandlerRules : ArchitectureTest
{
    private static IObjectProvider<Class> Handlers =>
        Classes()
            .That()
            .ResideInAssembly(
                ConferenceApplication,
                SpeakerApplication,
                TalkApplication,
                ConferencePersistence,
                SpeakerPersistence,
                TalkPersistence
            )
            .And()
            .HaveNameEndingWith("Handler");

    private static IObjectProvider<Interface> HandlerInterfaces =>
        Interfaces()
            .That()
            .ResideInAssembly(
                ConferenceApplication,
                SpeakerApplication,
                TalkApplication,
                ConferencePersistence,
                SpeakerPersistence,
                TalkPersistence
            )
            .And()
            .HaveNameEndingWith("Handler");

    private static IObjectProvider<Interface> BaseHandlerInterfaces =>
        Interfaces()
            .That()
            .ResideInAssembly(ConferenceDomain, SpeakerDomain, TalkDomain)
            .And()
            .HaveNameStartingWith("IHandler");

    [Fact]
    public void Handlers_ShouldNotCallMethodsOfOtherHandlers()
    {
        // A handler is always called through its interface, and Handle is declared once, in the
        // generic IHandler (see HandlerInterfaces_ShouldNotDeclareMembers). The call therefore
        // targets IHandler<TInput>.Handle, a constructed generic method that is not part of the
        // architecture's own method members, so NotCallAny(...) cannot match it. Instead the
        // declaring type of every called method is compared.
        Classes()
            .That()
            .Are(Handlers)
            .Should()
            .FollowCustomCondition(
                handler =>
                {
                    var handlerTypes = Handlers
                        .GetObjects(Architecture)
                        .Cast<IType>()
                        .Concat(HandlerInterfaces.GetObjects(Architecture))
                        .Concat(BaseHandlerInterfaces.GetObjects(Architecture))
                        .ToHashSet();

                    var calledHandlerMethods = handler
                        .Members.OfType<MethodMember>()
                        .SelectMany(method =>
                            method.MemberDependencies.OfType<MethodCallDependency>()
                        )
                        .Select(call => call.TargetMember)
                        .Where(target => target.DeclaringType != handler)
                        .Where(target => handlerTypes.Contains(target.DeclaringType))
                        .Select(target => target.FullName)
                        .Distinct()
                        .ToList();

                    return calledHandlerMethods.Count == 0
                        ? new ConditionResult(handler, true)
                        : new ConditionResult(
                            handler,
                            false,
                            "calls " + string.Join(", ", calledHandlerMethods)
                        );
                },
                "not call methods of other handlers"
            )
            .Because(
                "Handlers are independent units of behavior. "
                    + "Orchestration belongs in services, not handlers."
            )
            .Check(Architecture);
    }

    [Fact]
    public void HandlerInterfaces_ShouldExtendIHandler()
    {
        Interfaces()
            .That()
            .Are(HandlerInterfaces)
            .Should()
            .ImplementAnyInterfacesThat()
            .Are(BaseHandlerInterfaces)
            .Because("IHandler prescribes the single Handle method of every handler.")
            .Check(Architecture);
    }

    [Fact]
    public void HandlerInterfaces_ShouldNotDeclareMembers()
    {
        MethodMembers()
            .That()
            .AreDeclaredIn(HandlerInterfaces)
            .Should()
            .NotExist()
            .Because("Handle is declared once, in IHandler.")
            .Check(Architecture);
    }

    [Fact]
    public void Handlers_ShouldImplementOwnInterface()
    {
        Classes()
            .That()
            .Are(Handlers)
            .Should()
            .ImplementAnyInterfacesThat()
            .Are(HandlerInterfaces)
            .AndShould()
            .FollowCustomCondition(
                handler => handler.ImplementedInterfaces.Any(i => i.Name == "I" + handler.Name),
                "implement the interface I{Name} of their own name",
                "does not implement the interface I{Name} of its own name"
            )
            .Check(Architecture);
    }

    [Fact]
    public void Handlers_ShouldOnlyExposeHandle()
    {
        MethodMembers()
            .That()
            .AreDeclaredIn(Handlers)
            .And()
            .ArePublic()
            .And()
            .AreNoConstructors()
            .Should()
            .HaveNameStartingWith("Handle(")
            .Because("A handler handles exactly one command, query or event.")
            .Check(Architecture);
    }
}
