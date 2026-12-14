using MongoDB.Driver;

namespace ConferenceExample.EventStore;

public static class MongoCollectionExtensions
{
    /// <summary>
    /// Inserts the document unless one with the same id exists already, in which case it does
    /// nothing. Projections are fed at least once, so the event that creates a document can
    /// arrive again after the document exists — and after later events have changed it, which a
    /// second insert must not undo.
    /// </summary>
    public static async Task InsertOneIfAbsentAsync<T>(
        this IMongoCollection<T> collection,
        T document,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            await collection.InsertOneAsync(document, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex)
            when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey) { }
    }
}
