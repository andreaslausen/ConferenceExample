using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDeleted;

/// <summary>
/// A conference can only be deleted while it is a draft without submissions, so there is
/// nothing else (talk documents, ...) to clean up: dropping its document is all there is to do.
/// </summary>
public class ConferenceDeletedEventHandler(IConferenceDocumentRepository readModelRepository)
    : IConferenceDeletedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        await readModelRepository.Delete(storedEvent.AggregateId);
    }
}
