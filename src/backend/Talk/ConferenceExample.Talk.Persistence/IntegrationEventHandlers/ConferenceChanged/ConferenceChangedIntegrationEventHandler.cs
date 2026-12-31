using ConferenceExample.EventStore;
using ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;
using ConferenceExample.Talk.Persistence.Projections;

namespace ConferenceExample.Talk.Persistence.IntegrationEventHandlers.ConferenceChanged;

/// <summary>
/// Keeps the Talk BC's copy of a conference current: its name for a speaker's submission list, its
/// status and submission deadline as the hint behind <c>ISubmissionWindowReplica</c>.
/// </summary>
public class ConferenceChangedIntegrationEventHandler(IConferenceDocumentRepository repository)
    : IConferenceChangedIntegrationEventHandler
{
    public Task Handle(StoredEvent storedEvent)
    {
        var message = IntegrationEventSerializer.Deserialize<ConferenceChangedIntegrationEvent>(
            storedEvent
        );

        return repository.Save(
            new ConferenceDocument
            {
                Id = message.ConferenceId.ToString(),
                Name = message.Name,
                Status = message.Status,
                SubmissionDeadline = message.SubmissionDeadline,
                Version = storedEvent.Version,
            }
        );
    }
}
