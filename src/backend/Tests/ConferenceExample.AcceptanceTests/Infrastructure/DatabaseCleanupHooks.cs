using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// Scenarios share the one Testcontainers-backed MongoDB instance (see
/// AcceptanceTestEnvironment), so each scenario needs a clean database to stay isolated
/// from the last. Event collections are emptied rather than dropped: the event stores create
/// their indexes (including the unique aggregate/version one) once at startup, and dropping a
/// collection would silently take them away for every later scenario.
/// </summary>
[Binding]
public class DatabaseCleanupHooks
{
    [BeforeScenario]
    public async Task CleanDatabase()
    {
        // A scenario that moved the API's clock must not leave it moved for the next one.
        AcceptanceTestEnvironment.Factory.Clock.Reset();
        AcceptanceTestEnvironment.Factory.Logs.Clear();
        AcceptanceTestEnvironment.Factory.SubmissionProjectionFault.Reset();
        AcceptanceTestEnvironment.Factory.SubmissionWriteRace.Reset();
        AcceptanceTestEnvironment.Factory.SpeakerReplicationFault.Stop();

        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();

        var collectionNames = await (await database.ListCollectionNamesAsync()).ToListAsync();
        foreach (var collectionName in collectionNames)
        {
            await database
                .GetCollection<BsonDocument>(collectionName)
                .DeleteManyAsync(FilterDefinition<BsonDocument>.Empty);
        }
    }
}
