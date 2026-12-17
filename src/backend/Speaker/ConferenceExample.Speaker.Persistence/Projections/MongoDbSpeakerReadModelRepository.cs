using System.Text.RegularExpressions;
using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.Extensions;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.ValueObjects;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ConferenceExample.Speaker.Persistence.Projections;

/// <summary>
/// Backs all three speaker projection roles with a single Mongo collection:
/// <see cref="ISpeakerDocumentRepository"/> (projection writes, for the event handler),
/// <see cref="ISpeakerReadModelRepository"/> (domain reads, for query handlers), and
/// <see cref="ISpeakerLookup"/> (identity index, for command handlers). One collection, three
/// narrow interfaces segregated by consumer — see each interface for why it exists separately.
/// </summary>
public class MongoDbSpeakerReadModelRepository
    : ISpeakerDocumentRepository,
        ISpeakerReadModelRepository,
        ISpeakerLookup
{
    private readonly IMongoCollection<SpeakerDocument> _collection;

    public MongoDbSpeakerReadModelRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<SpeakerDocument>("speaker_readmodels");
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        var userIndexKeys = Builders<SpeakerDocument>.IndexKeys.Ascending(s => s.UserId);
        var userIndexModel = new CreateIndexModel<SpeakerDocument>(
            userIndexKeys,
            new CreateIndexOptions { Name = "idx_userId", Unique = true }
        );

        _collection.Indexes.CreateOne(userIndexModel);
    }

    public async Task<SpeakerDocument?> GetById(Guid speakerId)
    {
        var filter = Builders<SpeakerDocument>.Filter.Eq(s => s.Id, speakerId.ToString());
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    async Task<Result<SpeakerReadModel>> ISpeakerReadModelRepository.GetById(SpeakerId speakerId)
    {
        var id = speakerId.Value.Value;
        var filter = Builders<SpeakerDocument>.Filter.Eq(s => s.Id, id.ToString());
        var document = await _collection.Find(filter).FirstOrDefaultAsync();

        if (document is null)
        {
            return Error.NotFound($"Speaker with id {id} not found.");
        }

        return ToReadModel(document);
    }

    async Task<Result<SpeakerReadModel>> ISpeakerReadModelRepository.GetByUserId(UserId userId)
    {
        var document = await FindByUserId(userId);

        if (document is null)
        {
            return Error.NotFound("No speaker profile exists for this account.");
        }

        return ToReadModel(document);
    }

    async Task<(
        IReadOnlyList<SpeakerSearchResult> Items,
        int TotalCount
    )> ISpeakerReadModelRepository.Search(
        SearchTerm term,
        UserId excludedUserId,
        PageRequest pageRequest
    )
    {
        var builder = Builders<SpeakerDocument>.Filter;

        // Every token must appear in the first or the last name (case-insensitive substring).
        // Tokens are escaped: the user's input is a literal, never a pattern.
        var tokenFilters = term.Tokens.Select(token =>
        {
            var regex = new BsonRegularExpression(Regex.Escape(token), "i");
            return builder.Or(
                builder.Regex(s => s.FirstName, regex),
                builder.Regex(s => s.LastName, regex)
            );
        });

        var filter = builder.And(
            builder.Ne(s => s.UserId, excludedUserId.Value.Value.ToString()),
            builder.And(tokenFilters)
        );

        var countTask = _collection.CountDocumentsAsync(filter);
        var documentsTask = _collection
            .Find(filter)
            .SortBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ThenBy(s => s.Id)
            .Skip(pageRequest.Skip)
            .Limit(pageRequest.PageSize)
            .ToListAsync();

        await Task.WhenAll(countTask, documentsTask);

        IReadOnlyList<SpeakerSearchResult> items = documentsTask
            .Result.Select(d => new SpeakerSearchResult(d.Id.ToGuid(), d.FirstName, d.LastName))
            .ToList();
        return (items, (int)countTask.Result);
    }

    async Task<SpeakerId?> ISpeakerLookup.FindSpeakerIdByUserId(UserId userId)
    {
        var document = await FindByUserId(userId);
        return document is null ? null : new SpeakerId(document.Id.ToGuid());
    }

    private async Task<SpeakerDocument?> FindByUserId(UserId userId)
    {
        var filter = Builders<SpeakerDocument>.Filter.Eq(
            s => s.UserId,
            userId.Value.Value.ToString()
        );
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    private static SpeakerReadModel ToReadModel(SpeakerDocument document) =>
        new(
            document.Id.ToGuid(),
            document.UserId.ToGuid(),
            document.FirstName,
            document.LastName,
            document.Biography,
            document.Company,
            document.Website,
            document.Links
        );

    public async Task Save(SpeakerDocument document)
    {
        await _collection.InsertOneIfAbsentAsync(document);
    }

    public async Task Update(SpeakerDocument document)
    {
        var filter = Builders<SpeakerDocument>.Filter.And(
            Builders<SpeakerDocument>.Filter.Eq(s => s.Id, document.Id),
            Builders<SpeakerDocument>.Filter.Lt(s => s.Version, document.Version)
        );

        _ = await _collection.ReplaceOneAsync(filter, document);
    }
}
