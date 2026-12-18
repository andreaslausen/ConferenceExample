using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceCreated;

public class ConferenceCreatedEventHandler(IConferenceDocumentRepository readModelRepository)
    : IConferenceCreatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var newReadModel = new ConferenceDocument
        {
            Id = storedEvent.AggregateId.ToString(),
            Name = payload.Name,
            Start = payload.Start,
            End = payload.End,
            LocationName = payload.LocationName,
            Street = payload.Street,
            City = payload.City,
            State = payload.State,
            PostalCode = payload.PostalCode,
            Country = payload.Country,
            OrganizerId = payload.OrganizerId.ToString(),
            Status = payload.Status,
            Description = payload.Description,
            Website = payload.Website,
            SpeakerNotes = payload.SpeakerNotes,
            SubmissionDeadline = payload.SubmissionDeadline,
            CreatedAt = storedEvent.OccurredAt,
            LastModifiedAt = storedEvent.OccurredAt,
            Version = storedEvent.Version,
        };

        await readModelRepository.Save(newReadModel);
    }

    private record Payload(
        string Name,
        DateTimeOffset? Start,
        DateTimeOffset? End,
        string? LocationName,
        string? Street,
        string? City,
        string? State,
        string? PostalCode,
        string? Country,
        Guid OrganizerId,
        string Status,
        string? Description = null,
        string? Website = null,
        string? SpeakerNotes = null,
        DateTimeOffset? SubmissionDeadline = null
    );
}
