namespace ConferenceExample.ArchitectureTests;

public class ConferenceDependencyRules : ArchitectureTest
{
    [Fact]
    public void ConferenceDomain_ShouldOnlyDependOnItself()
    {
        Dependencies.Check(ConferenceDomain, [], "System");
    }

    [Fact]
    public void ConferenceApplication_ShouldOnlyDependOnItselfAndConferenceDomain()
    {
        Dependencies.Check(
            ConferenceApplication,
            [ConferenceDomain],
            "System",
            "Microsoft.Extensions"
        );
    }

    [Fact]
    public void ConferencePersistence_ShouldOnlyDependOnItselfAndConferenceDomainAndEventStore()
    {
        Dependencies.Check(
            ConferencePersistence,
            [ConferenceDomain, EventStore],
            "System",
            "Microsoft.Extensions.DependencyInjection",
            "Microsoft.Extensions.Logging", // the event store logs through the ILogger abstraction
            "MongoDB"
        );
    }
}
