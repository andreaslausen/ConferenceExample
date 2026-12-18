using System.Text.Json;
using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.EventHandlers.ConferenceDetailsUpdated;

/// <summary>
/// Keeps the conference's name available for a speaker's submission list (display data only — see
/// <see cref="ConferenceExample.Talk.Domain.ConferenceManagement.IConferenceReplica"/>) and its
/// submission deadline, the hint behind <c>ISubmissionWindowReplica</c>.
/// </summary>
public class ConferenceDetailsUpdatedEventHandler(IConferenceDocumentRepository repository)
    : IConferenceDetailsUpdatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        await repository.UpdateDetails(
            storedEvent.AggregateId,
            payload.Name,
            payload.SubmissionDeadline,
            storedEvent.Version
        );
    }

    private record Payload(string Name, DateTimeOffset? SubmissionDeadline = null);
}
