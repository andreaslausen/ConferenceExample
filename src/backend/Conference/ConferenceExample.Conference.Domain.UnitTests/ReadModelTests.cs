using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;

namespace ConferenceExample.Conference.Domain.UnitTests;

public class ReadModelTests
{
    [Fact]
    public void ConferenceReadModel_Constructor_InitializesProperties()
    {
        var id = Guid.CreateVersion7();
        var start = DateTimeOffset.UtcNow;
        var end = start.AddDays(1);

        var readModel = new ConferenceReadModel(
            id,
            "Name",
            start,
            end,
            "Springfield",
            "IL",
            "62701",
            "US",
            "Draft"
        );

        Assert.Equal(id, readModel.Id);
        Assert.Equal("Name", readModel.Name);
        Assert.Equal(start, readModel.Start);
        Assert.Equal(end, readModel.End);
        Assert.Equal("Springfield", readModel.City);
        Assert.Equal("IL", readModel.State);
        Assert.Equal("62701", readModel.PostalCode);
        Assert.Equal("US", readModel.Country);
        Assert.Equal("Draft", readModel.Status);
    }

    [Fact]
    public void ConferenceDetailsReadModel_Constructor_InitializesProperties()
    {
        var id = Guid.CreateVersion7();
        var organizerId = new OrganizerId(GuidV7.NewGuid());
        var start = DateTimeOffset.UtcNow;
        var end = start.AddDays(1);
        var deadline = start.AddDays(-30);
        var talkType = new ConferenceTalkTypeReadModel(Guid.CreateVersion7(), "Talk", 45);
        var room = new ConferenceRoomReadModel(Guid.CreateVersion7(), "Main Hall", 200);
        var timeSlot = new ConferenceTimeSlotReadModel(Guid.CreateVersion7(), start, end);

        var readModel = new ConferenceDetailsReadModel(
            id,
            "Name",
            start,
            end,
            "Venue",
            "123 Main St",
            "Springfield",
            "IL",
            "62701",
            "US",
            organizerId,
            "Draft",
            [talkType],
            [room],
            [timeSlot],
            "Description",
            "https://example.org",
            "Speaker notes",
            deadline
        );

        Assert.Equal(id, readModel.Id);
        Assert.Equal("Name", readModel.Name);
        Assert.Equal(start, readModel.Start);
        Assert.Equal(end, readModel.End);
        Assert.Equal("Venue", readModel.LocationName);
        Assert.Equal("123 Main St", readModel.Street);
        Assert.Equal("Springfield", readModel.City);
        Assert.Equal("IL", readModel.State);
        Assert.Equal("62701", readModel.PostalCode);
        Assert.Equal("US", readModel.Country);
        Assert.Equal(organizerId, readModel.OrganizerId);
        Assert.Equal("Draft", readModel.Status);
        Assert.Equal(talkType, Assert.Single(readModel.TalkTypes));
        Assert.Equal(room, Assert.Single(readModel.Rooms));
        Assert.Equal(timeSlot, Assert.Single(readModel.TimeSlots));
        Assert.Equal("Description", readModel.Description);
        Assert.Equal("https://example.org", readModel.Website);
        Assert.Equal("Speaker notes", readModel.SpeakerNotes);
        Assert.Equal(deadline, readModel.SubmissionDeadline);
    }

    [Fact]
    public void ConferenceTalkReadModel_Constructor_InitializesProperties()
    {
        var id = Guid.CreateVersion7();
        var speakerId = Guid.CreateVersion7();
        var talkTypeId = Guid.CreateVersion7();
        var roomId = Guid.CreateVersion7();
        var slotStart = DateTimeOffset.UtcNow;
        var slotEnd = slotStart.AddMinutes(45);
        var coSpeaker = new ConferenceTalkCoSpeaker(
            Guid.CreateVersion7(),
            "John",
            "Roe",
            "Co bio",
            "Co company",
            ["https://example.com/john"]
        );

        var readModel = new ConferenceTalkReadModel(
            id,
            "Title",
            "Abstract",
            speakerId,
            "Jane",
            "Doe",
            "Bio",
            [coSpeaker],
            "Accepted",
            ["tag1"],
            talkTypeId,
            slotStart,
            slotEnd,
            roomId,
            "Main Hall",
            "Reason",
            4,
            "Comment",
            "Company",
            ["https://example.com/jane"],
            "de",
            "Beginner",
            "Notes"
        );

        Assert.Equal(id, readModel.Id);
        Assert.Equal("Title", readModel.Title);
        Assert.Equal("Abstract", readModel.Abstract);
        Assert.Equal(speakerId, readModel.SpeakerId);
        Assert.Equal("Jane", readModel.SpeakerFirstName);
        Assert.Equal("Doe", readModel.SpeakerLastName);
        Assert.Equal("Bio", readModel.SpeakerBiography);
        Assert.Equal(coSpeaker, Assert.Single(readModel.CoSpeakers));
        Assert.Equal("Accepted", readModel.Status);
        Assert.Equal(["tag1"], readModel.Tags);
        Assert.Equal(talkTypeId, readModel.TalkTypeId);
        Assert.Equal(slotStart, readModel.SlotStart);
        Assert.Equal(slotEnd, readModel.SlotEnd);
        Assert.Equal(roomId, readModel.RoomId);
        Assert.Equal("Main Hall", readModel.RoomName);
        Assert.Equal("Reason", readModel.DecisionReason);
        Assert.Equal(4, readModel.Rating);
        Assert.Equal("Comment", readModel.ReviewComment);
        Assert.Equal("Company", readModel.SpeakerCompany);
        Assert.Equal(["https://example.com/jane"], readModel.SpeakerLinks!);
        Assert.Equal("de", readModel.Language);
        Assert.Equal("Beginner", readModel.Level);
        Assert.Equal("Notes", readModel.OrganizerNotes);
        Assert.Equal("John", coSpeaker.FirstName);
        Assert.Equal("Roe", coSpeaker.LastName);
        Assert.Equal("Co bio", coSpeaker.Biography);
        Assert.Equal("Co company", coSpeaker.Company);
        Assert.Equal(["https://example.com/john"], coSpeaker.Links!);
        Assert.NotEqual(Guid.Empty, coSpeaker.SpeakerId);
    }

    [Fact]
    public void ConferenceTalkFilter_Constructor_InitializesProperties()
    {
        var filter = new ConferenceTalkFilter(TalkStatus.Accepted, new ReviewRating(3), true);

        Assert.Equal(TalkStatus.Accepted, filter.Status);
        Assert.Equal(new ReviewRating(3), filter.MinRating);
        Assert.True(filter.SortByRating);
    }
}
