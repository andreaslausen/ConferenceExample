namespace ConferenceExample.ArchitectureTests;

public class ApiDependencyRules : ArchitectureTest
{
    [Fact]
    public void ApiControllers_ShouldOnlyDependOn_ApplicationDomainAndAuthentication()
    {
        Dependencies.Check(
            Architecture,
            "ConferenceExample.API.Controllers",
            [
                ConferenceApplication,
                SpeakerApplication,
                TalkApplication,
                ConferenceDomain,
                SpeakerDomain,
                TalkDomain,
                Authentication,
            ],
            "ConferenceExample.API.Extensions", // ResultExtensions: maps Result to HTTP responses
            "System",
            "Microsoft"
        );
    }
}
