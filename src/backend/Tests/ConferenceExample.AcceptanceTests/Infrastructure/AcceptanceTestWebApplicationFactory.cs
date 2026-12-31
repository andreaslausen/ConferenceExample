using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.Talk.Persistence.Projections;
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
    /// <summary>The API's clock; scenarios move it with <see cref="AdjustableTimeProvider.Shift"/>.</summary>
    public AdjustableTimeProvider Clock { get; } = new();

    /// <summary>What the API logged, for scenarios that assert on the log.</summary>
    public CapturedLogEvents Logs { get; } = new();

    /// <summary>Lets a scenario break the projection of its next submission.</summary>
    public SubmissionProjectionFault SubmissionProjectionFault { get; } = new();

    /// <summary>Lets a scenario have two contexts' events change a submission at the same time.</summary>
    public SubmissionWriteRace SubmissionWriteRace { get; } = new();

    /// <summary>Lets a scenario hold back the Conference context's copy of the speakers.</summary>
    public SpeakerReplicationFault SpeakerReplicationFault { get; } = new();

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

            // The submission repository the handlers write through, breakable by a scenario.
            services.RemoveAll<ITalkSubmissionDocumentRepository>();
            services.AddScoped<ITalkSubmissionDocumentRepository>(
                provider => new FaultInjectingTalkSubmissionDocumentRepository(
                    provider.GetRequiredService<MongoDbTalkSubmissionReadModelRepository>(),
                    SubmissionProjectionFault,
                    SubmissionWriteRace
                )
            );

            // The Conference context's copy of the speakers, breakable by a scenario.
            services.RemoveAll<ISpeakerDocumentRepository>();
            services.AddScoped<ISpeakerDocumentRepository>(
                provider => new FaultInjectingSpeakerDocumentRepository(
                    ActivatorUtilities.CreateInstance<ConferenceExample.Conference.Persistence.Projections.MongoDbSpeakerReplica>(
                        provider
                    ),
                    SpeakerReplicationFault
                )
            );

            // One more Serilog sink, next to console and file, that the scenarios can read.
            services.AddSingleton<ILogEventSink>(Logs);
        });
    }
}
