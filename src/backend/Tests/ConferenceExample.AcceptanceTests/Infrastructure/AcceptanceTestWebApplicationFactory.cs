using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MongoDB.Driver;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

public class AcceptanceTestWebApplicationFactory(string mongoConnectionString)
    : WebApplicationFactory<Program>
{
    /// <summary>The API's clock; scenarios move it with <see cref="AdjustableTimeProvider.Shift"/>.</summary>
    public AdjustableTimeProvider Clock { get; } = new();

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
        });
    }
}
