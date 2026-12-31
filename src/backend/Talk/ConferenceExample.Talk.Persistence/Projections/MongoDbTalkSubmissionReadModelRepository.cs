using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.Extensions;
using ConferenceExample.Talk.Domain.TalkManagement;
using MongoDB.Driver;

namespace ConferenceExample.Talk.Persistence.Projections;

public class MongoDbTalkSubmissionReadModelRepository
    : ITalkSubmissionDocumentRepository,
        ITalkSubmissionReadModelRepository
{
    private readonly IMongoCollection<TalkSubmissionDocument> _collection;

    public MongoDbTalkSubmissionReadModelRepository(IMongoDatabase database)
    {
        _collection = database.GetCollection<TalkSubmissionDocument>(
            TalkSubmissionDocument.CollectionName
        );
        CreateIndexes();
    }

    private void CreateIndexes()
    {
        var talkIndexKeys = Builders<TalkSubmissionDocument>.IndexKeys.Ascending(s => s.TalkId);
        var talkIndexModel = new CreateIndexModel<TalkSubmissionDocument>(
            talkIndexKeys,
            new CreateIndexOptions { Name = "idx_talkId" }
        );

        var speakerIndexKeys = Builders<TalkSubmissionDocument>.IndexKeys.Ascending(s =>
            s.SpeakerId
        );
        var speakerIndexModel = new CreateIndexModel<TalkSubmissionDocument>(
            speakerIndexKeys,
            new CreateIndexOptions { Name = "idx_speakerId" }
        );

        _collection.Indexes.CreateMany([talkIndexModel, speakerIndexModel]);
    }

    public async Task<TalkSubmissionDocument?> Get(Guid talkId, Guid conferenceId)
    {
        var filter = Builders<TalkSubmissionDocument>.Filter.Eq(
            s => s.Id,
            TalkSubmissionDocument.BuildId(talkId, conferenceId)
        );
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    Task<IReadOnlyList<TalkSubmissionReadModel>> ITalkSubmissionReadModelRepository.GetByTalkId(
        TalkId talkId
    ) => FindByTalkIds([talkId]);

    Task<IReadOnlyList<TalkSubmissionReadModel>> ITalkSubmissionReadModelRepository.GetByTalkIds(
        IReadOnlyCollection<TalkId> talkIds
    ) => FindByTalkIds(talkIds);

    private async Task<IReadOnlyList<TalkSubmissionReadModel>> FindByTalkIds(
        IReadOnlyCollection<TalkId> talkIds
    )
    {
        if (talkIds.Count == 0)
        {
            return [];
        }

        // Withdrawn submissions are only markers; documents without the field predate it.
        var filter = Builders<TalkSubmissionDocument>.Filter.And(
            Builders<TalkSubmissionDocument>.Filter.In(
                s => s.TalkId,
                talkIds.Select(id => id.Value.Value.ToString())
            ),
            Builders<TalkSubmissionDocument>.Filter.Ne(s => s.Withdrawn, true)
        );

        var documents = await _collection.Find(filter).SortBy(s => s.SubmittedAt).ToListAsync();

        return documents
            .Select(d => new TalkSubmissionReadModel(
                d.TalkId.ToGuid(),
                d.ConferenceId.ToGuid(),
                d.TalkTypeId.ToGuid(),
                d.Status,
                d.Reason,
                d.ReasonCode,
                d.SubmittedAt,
                d.Title,
                d.Abstract,
                d.Tags,
                d.SlotStart,
                d.SlotEnd,
                d.RoomName,
                d.DecisionReason,
                d.DecisionChangedAt,
                d.ScheduleChangedAt,
                d.WithdrawalRequested,
                d.WithdrawalRefusedAt
            ))
            .ToList();
    }

    public async Task Save(TalkSubmissionDocument document)
    {
        await _collection.InsertOneIfAbsentAsync(document);
    }

    public async Task Update(TalkSubmissionDocument document)
    {
        var readRevision = document.Revision;
        document.Revision = readRevision + 1;

        var result = await _collection.ReplaceOneAsync(
            s => s.Id == document.Id && s.Revision == readRevision,
            document
        );

        if (result.MatchedCount == 0)
        {
            throw new ConcurrencyException(
                $"Submission {document.Id} has been changed since revision {readRevision} was read."
            );
        }
    }
}
