using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MongoDB.Driver;
using Serilog.Core;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

public class AcceptanceTestWebApplicationFactory(string mongoConnectionString)
    : WebApplicationFactory<Program>
{
    public const string OrganizerInvitationCodeKey = "Registration:OrganizerInvitationCode";

    /// <summary>The invitation code the API of the acceptance tests accepts for organizers.</summary>
    public const string TestOrganizerInvitationCode = "test-organizer-code";

    /// <summary>The API's clock; scenarios move it with <see cref="AdjustableTimeProvider.Shift"/>.</summary>
    public AdjustableTimeProvider Clock { get; } = new();

    /// <summary>What the API logged, for scenarios that assert on the log.</summary>
    public CapturedLogEvents Logs { get; } = new();

    /// <summary>
    /// Changes the invitation code the running API expects for organizers (the setting is read
    /// on every registration); <c>null</c> configures none, which disables organizer registration.
    /// </summary>
    public void ConfigureOrganizerInvitationCode(string? code)
    {
        var configuration = (IConfigurationRoot)Services.GetRequiredService<IConfiguration>();
        configuration[OrganizerInvitationCodeKey] = code;
        // Setting a value does not tell the options monitor; reloading does.
        configuration.Reload();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(
            (_, config) =>
            {
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Jwt:Secret"] = "TestSecretKeyMinimum32CharactersLongForHS256Algorithm",
                        ["Jwt:Issuer"] = "ConferenceExample.Tests",
                        ["Jwt:Audience"] = "ConferenceExample.AcceptanceTests",
                        ["Jwt:ExpirationHours"] = "24",
                        [OrganizerInvitationCodeKey] = TestOrganizerInvitationCode,
                        // Logging stays configuration: the development override to Debug is
                        // dropped (so is its noise), and the log file goes to the temp directory
                        // instead of the API project's logs folder.
                        ["Serilog:MinimumLevel:Override:ConferenceExample"] = "Information",
                        ["Serilog:MinimumLevel:Default"] = "Information",
                        ["Serilog:WriteTo:File:Args:path"] = Path.Combine(
                            Path.GetTempPath(),
                            "conference-example-acceptance-tests",
                            "api-.log"
                        ),
                    }
                );
            }
        );

        builder.ConfigureServices(services =>
        {
            // Replace the configured IMongoDatabase with the Testcontainers instance
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IMongoDatabase));
            if (descriptor is not null)
                services.Remove(descriptor);

            var mongoClient = new MongoClient(mongoConnectionString);
            var database = mongoClient.GetDatabase("conference_example_acceptance_tests");
            services.AddSingleton(database);

            // The clock the handlers read "now" from, which a scenario can set back or forward.
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            // One more Serilog sink, next to console and file, that the scenarios can read.
            services.AddSingleton<ILogEventSink>(Logs);
        });
    }
}
