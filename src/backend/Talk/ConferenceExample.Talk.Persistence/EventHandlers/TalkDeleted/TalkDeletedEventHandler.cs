using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.TalkDeleted;

/// <summary>
/// Drops the talk from the speaker's list. Submission documents are left in place: they carry
/// what the conferences received, and the conferences still hold those submissions.
/// </summary>
public class TalkDeletedEventHandler(ITalkDocumentRepository readModelRepository)
    : ITalkDeletedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        await readModelRepository.Delete(storedEvent.AggregateId);
    }
}
