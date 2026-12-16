using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceCreated;

/// <summary>
/// Keeps the conference's name available for a speaker's submission list (display data only — see
/// <see cref="ConferenceExample.Talk.Domain.ConferenceManagement.IConferenceReplica"/>) and notes the
/// status and submission deadline it starts out with.
/// </summary>
public class ConferenceCreatedEventHandler(IConferenceDocumentRepository repository)
    : IConferenceCreatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.Save(
            new ConferenceDocument
            {
                Id = storedEvent.AggregateId.ToString(),
                Name = payload.Name,
                Status = payload.Status ?? string.Empty,
                SubmissionDeadline = payload.SubmissionDeadline,
                Version = storedEvent.Version,
            }
        );
    }

    private record Payload(string Name, string? Status, DateTimeOffset? SubmissionDeadline = null);
}
