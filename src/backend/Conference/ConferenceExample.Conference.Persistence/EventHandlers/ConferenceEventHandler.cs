using System.Text.Json;
using ConferenceExample.Conference.Persistence.Projections;
using ConferenceExample.EventStore;

namespace ConferenceExample.Conference.Persistence.EventHandlers;

/// <summary>
/// Updates Conference Read Models in response to slim Conference domain events.
/// Each handler applies only the delta carried by its event.
/// </summary>
public class ConferenceEventHandler
{
    private readonly IConferenceDocumentRepository _readModelRepository;

    public ConferenceEventHandler(IConferenceDocumentRepository readModelRepository)
    {
        _readModelRepository = readModelRepository;
    }

    public async Task HandleConferenceCreated(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<ConferenceCreatedPayload>(storedEvent.Payload);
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
            CreatedAt = storedEvent.OccurredAt,
            LastModifiedAt = storedEvent.OccurredAt,
            Version = storedEvent.Version,
        };

        await _readModelRepository.Save(newReadModel);
    }

    public async Task HandleConferenceRenamed(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<RenamedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.Name = payload.Name;
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleConferenceStatusChanged(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<StatusChangedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        readModel.Status = payload.Status;
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    /// <summary>
    /// A conference can only be deleted while it is a draft without submissions, so there is
    /// nothing else (talk documents, ...) to clean up: dropping its document is all there is to do.
    /// </summary>
    public async Task HandleConferenceDeleted(StoredEvent storedEvent)
    {
        await _readModelRepository.Delete(storedEvent.AggregateId);
    }

    public async Task HandleConferenceDetailsUpdated(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<DetailsUpdatedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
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
        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleTalkTypeDefined(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TalkTypeDefinedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var talkTypeId = payload.TalkTypeId.ToString();
        if (readModel.TalkTypes.All(tt => tt.Id != talkTypeId))
        {
            readModel.TalkTypes.Add(
                new ConferenceDocument.TalkTypeDocument
                {
                    Id = talkTypeId,
                    Name = payload.TalkTypeName,
                    DurationInMinutes = payload.TalkTypeDurationInMinutes,
                }
            );
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleTalkTypeRemoved(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TalkTypeRemovedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var talkTypeId = payload.TalkTypeId.ToString();
        readModel.TalkTypes.RemoveAll(tt => tt.Id == talkTypeId);

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleRoomAdded(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<RoomAddedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var roomId = payload.RoomId.ToString();
        if (readModel.Rooms.All(r => r.Id != roomId))
        {
            readModel.Rooms.Add(
                new ConferenceDocument.RoomDocument { Id = roomId, Name = payload.RoomName }
            );
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleRoomRemoved(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<RoomRemovedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var roomId = payload.RoomId.ToString();
        readModel.Rooms.RemoveAll(r => r.Id == roomId);

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleTimeSlotAdded(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TimeSlotAddedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var timeSlotId = payload.TimeSlotId.ToString();
        if (readModel.TimeSlots.All(s => s.Id != timeSlotId))
        {
            readModel.TimeSlots.Add(
                new ConferenceDocument.TimeSlotDocument
                {
                    Id = timeSlotId,
                    Start = payload.SlotStart,
                    End = payload.SlotEnd,
                }
            );
        }

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    public async Task HandleTimeSlotRemoved(StoredEvent storedEvent)
    {
        var payload = JsonSerializer.Deserialize<TimeSlotRemovedPayload>(storedEvent.Payload);
        if (payload is null)
            return;

        var readModel = await _readModelRepository.GetById(storedEvent.AggregateId);
        if (readModel is null)
            return;

        var timeSlotId = payload.TimeSlotId.ToString();
        readModel.TimeSlots.RemoveAll(s => s.Id == timeSlotId);

        readModel.LastModifiedAt = storedEvent.OccurredAt;
        readModel.Version = storedEvent.Version;

        await _readModelRepository.Update(readModel);
    }

    private record ConferenceCreatedPayload(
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
        string Status
    );

    private record RenamedPayload(string Name);

    private record StatusChangedPayload(string Status);

    private record DetailsUpdatedPayload(
        string Name,
        DateTimeOffset? Start,
        DateTimeOffset? End,
        string? LocationName,
        string? Street,
        string? City,
        string? State,
        string? PostalCode,
        string? Country
    );

    private record TalkTypeDefinedPayload(
        Guid TalkTypeId,
        string TalkTypeName,
        int TalkTypeDurationInMinutes
    );

    private record TalkTypeRemovedPayload(Guid TalkTypeId);

    private record RoomAddedPayload(Guid RoomId, string RoomName);

    private record RoomRemovedPayload(Guid RoomId);

    private record TimeSlotAddedPayload(
        Guid TimeSlotId,
        DateTimeOffset SlotStart,
        DateTimeOffset SlotEnd
    );

    private record TimeSlotRemovedPayload(Guid TimeSlotId);
}
