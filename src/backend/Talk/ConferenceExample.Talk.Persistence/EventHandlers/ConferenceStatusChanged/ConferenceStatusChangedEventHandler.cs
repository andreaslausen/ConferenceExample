using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceStatusChanged;

/// <summary>
/// Notes that a conference has published its program, so a talk it accepted can no longer be edited
/// or deleted by its speaker. Every other status is of no interest to the Talk BC.
/// </summary>
public class ConferenceStatusChangedEventHandler(IConferenceDocumentRepository repository)
    : IConferenceStatusChangedEventHandler
{
    // Mirrors the Conference BC's ConferenceStatus.ProgramPublished, which Talk.Persistence must
    // not reference (bounded context isolation, enforced by TalkDependencyRules).
    private const string ProgramPublishedStatus = "ProgramPublished";

    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload?.Status != ProgramPublishedStatus)
            return;

        await repository.MarkProgramPublished(storedEvent.AggregateId, storedEvent.Version);
    }

    private record Payload(string Status);
}
