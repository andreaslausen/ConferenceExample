using ArchUnitNET.xUnit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ConferenceExample.ArchitectureTests;

/// <summary>
/// Architecture rules that enforce Event Sourcing and CQRS principles.
/// These rules ensure proper separation between Commands (write side) and Queries (read side).
/// </summary>
public class EventSourcingRules : ArchitectureTest
{
    /// <summary>
    /// Enforces that CommandHandlers never use ReadModel repositories.
    /// Commands must reconstruct state from the EventStore (Single Source of Truth).
    /// ReadModels are ONLY for Queries, never for Commands.
    /// </summary>
    [Fact]
    public void CommandHandlers_ShouldNotUseReadModelRepositories()
    {
        // Define what a CommandHandler is
        var commandHandlers = Types()
            .That()
            .ResideInAssembly(ConferenceApplication, SpeakerApplication, TalkApplication)
            .And()
            .HaveNameEndingWith("CommandHandler");

        // Define what ReadModel repositories are
        // These are repositories that return DTOs/ReadModels instead of domain aggregates
        var readModelRepositories = Types()
            .That()
            .ResideInAssembly(ConferencePersistence, SpeakerPersistence, TalkPersistence)
            .And()
            .HaveNameEndingWith("ReadModelRepository");

        // Rule: CommandHandlers should never depend on ReadModel repositories
        var rule = commandHandlers
            .Should()
            .NotDependOnAny(readModelRepositories)
            .Because(
                "Commands must use the EventStore as the Single Source of Truth. "
                    + "ReadModels are projections for Queries only and should never be used for write operations."
            );

        rule.Check(Architecture);
    }

    /// <summary>
    /// Enforces that CommandHandlers never call methods on ReadModel repositories.
    /// This is a stricter check than dependency checking.
    /// </summary>
    [Fact]
    public void CommandHandlers_ShouldNotCallReadModelRepositories()
    {
        // Define what a CommandHandler is
        var commandHandlers = Types()
            .That()
            .ResideInAssembly(ConferenceApplication, SpeakerApplication, TalkApplication)
            .And()
            .HaveNameEndingWith("CommandHandler");

        // Define ReadModel repository interfaces
        var readModelRepositoryInterfaces = Interfaces()
            .That()
            .ResideInAssembly(ConferenceDomain, SpeakerDomain, TalkDomain)
            .And()
            .HaveNameEndingWith("ReadModelRepository");

        // Rule: CommandHandlers should never call ReadModel repository methods
        var rule = MethodMembers()
            .That()
            .AreDeclaredIn(commandHandlers)
            .Should()
            .NotCallAny(
                MethodMembers()
                    .That()
                    .ArePublic()
                    .And()
                    .AreDeclaredIn(readModelRepositoryInterfaces)
            )
            .Because(
                "Commands must reconstruct state from EventStore, not from ReadModels. "
                    + "ReadModels are for Queries only."
            )
            .WithoutRequiringPositiveResults();

        rule.Check(Architecture);
    }

    /// <summary>
    /// Enforces that classes in Application layer that handle Commands
    /// do not depend on types that are clearly ReadModel DTOs.
    /// </summary>
    [Fact]
    public void CommandHandlers_ShouldNotDependOnReadModelDtos()
    {
        // Define what a CommandHandler is
        var commandHandlers = Types()
            .That()
            .ResideInAssembly(ConferenceApplication, SpeakerApplication, TalkApplication)
            .And()
            .HaveNameEndingWith("CommandHandler");

        // Define ReadModel DTOs - these typically have "ReadModel" in their name
        var readModelDtos = Types()
            .That()
            .ResideInAssembly(ConferencePersistence, SpeakerPersistence, TalkPersistence)
            .And()
            .HaveNameContaining("ReadModel");

        // Rule: CommandHandlers should not depend on ReadModel DTOs
        var rule = commandHandlers
            .Should()
            .NotDependOnAny(readModelDtos)
            .Because(
                "Commands should work with domain aggregates from EventStore, not ReadModel DTOs."
            );

        rule.Check(Architecture);
    }

    /// <summary>
    /// Closes the back door of the rules above: they only see the types a command handler names, so
    /// a differently named interface implemented by a ReadModel repository would slip through. The
    /// one exception is a <c>*Lookup</c>, the identity index described in .agents/architecture.md.
    /// </summary>
    [Fact]
    public void CommandHandlers_ShouldNotUseInterfacesImplementedByReadModelRepositories()
    {
        var readModelRepositories = new[]
        {
            ConferencePersistence,
            SpeakerPersistence,
            TalkPersistence,
        }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && type.Name.EndsWith("ReadModelRepository"))
            .ToList();
        Assert.NotEmpty(readModelRepositories);

        var violations = new[] { ConferenceApplication, SpeakerApplication, TalkApplication }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsClass && type.Name.EndsWith("CommandHandler"))
            .SelectMany(handler =>
                handler
                    .GetConstructors()
                    .SelectMany(constructor => constructor.GetParameters())
                    .Select(parameter => parameter.ParameterType)
                    .Where(dependency =>
                        dependency.IsInterface && !dependency.Name.EndsWith("Lookup")
                    )
                    .SelectMany(dependency =>
                        readModelRepositories
                            .Where(dependency.IsAssignableFrom)
                            .Select(repository =>
                                $"{handler.Name} uses {dependency.Name}, implemented by {repository.Name}"
                            )
                    )
            )
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    /// <summary>
    /// Enforces that QueryHandlers never depend on aggregate repositories.
    /// Queries read from ReadModels only; loading an aggregate means replaying its events.
    /// </summary>
    [Fact]
    public void QueryHandlers_ShouldNotUseAggregateRepositories()
    {
        var queryHandlers = Types()
            .That()
            .ResideInAssembly(ConferenceApplication, SpeakerApplication, TalkApplication)
            .And()
            .HaveNameEndingWith("QueryHandler");

        // Aggregate repositories: the Domain's "I*Repository" interfaces that are not read model
        // repositories (IConferenceRepository, ITalkRepository, ISpeakerRepository, ...).
        var aggregateRepositories = Interfaces()
            .That()
            .ResideInAssembly(ConferenceDomain, SpeakerDomain, TalkDomain)
            .And()
            .HaveNameEndingWith("Repository")
            .And()
            .DoNotHaveNameEndingWith("ReadModelRepository");

        var rule = queryHandlers
            .Should()
            .NotDependOnAny(aggregateRepositories)
            .Because(
                "Queries must read from ReadModels. Loading an aggregate from the EventStore "
                    + "on the read side bypasses CQRS."
            );

        rule.Check(Architecture);
    }

    /// <summary>
    /// Enforces that QueryHandlers never depend on an event store, directly or through the
    /// bounded context's own event store abstraction.
    /// </summary>
    [Fact]
    public void QueryHandlers_ShouldNotUseEventStores()
    {
        var queryHandlers = Types()
            .That()
            .ResideInAssembly(ConferenceApplication, SpeakerApplication, TalkApplication)
            .And()
            .HaveNameEndingWith("QueryHandler");

        var eventStores = Types()
            .That()
            .ResideInAssembly(
                EventStore,
                ConferencePersistence,
                SpeakerPersistence,
                TalkPersistence
            )
            .And()
            .HaveNameEndingWith("EventStore");

        var rule = queryHandlers
            .Should()
            .NotDependOnAny(eventStores)
            .Because("Queries must read from ReadModels, never from the EventStore.");

        rule.Check(Architecture);
    }
}
