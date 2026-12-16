using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers.ConferenceDetailsUpdated;

public class ConferenceDetailsUpdatedEventHandler(IConferenceDocumentRepository readModelRepository)
    : IConferenceDetailsUpdatedEventHandler
{
    public async Task Handle(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<Payload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.Name = payload.Name;
        readModel.Start = payload.Start;
        readModel.End = payload.End;
        readModel.LocationName = payload.LocationName;
        readModel.Street = payload.Street;
        readModel.City = payload.City;
        readModel.State = payload.State;
        readModel.PostalCode = payload.PostalCode;
        readModel.Country = payload.Country;
        readModel.Description = payload.Description;
        readModel.Website = payload.Website;
        readModel.SpeakerNotes = payload.SpeakerNotes;
        readModel.SubmissionDeadline = payload.SubmissionDeadline;

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await readModelRepository.Update(readModel);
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
        string? Description = null,
        string? Website = null,
        string? SpeakerNotes = null,
        DateTimeOffset? SubmissionDeadline = null
    );
}
