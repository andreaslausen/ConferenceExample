namespace ConferenceExample.Conference.Domain.UnitTests;

using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.TimeSlotManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using Xunit;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

public class ConferenceTests
{
    [Fact]
    public void Create_ValidParameters_InitializesProperties()
    {
        // Arrange & Act
        var conference = CreateValidConference();

        // Assert
        Assert.NotNull(conference.Id);
        Assert.Equal("Test Conference", conference.Name.Value);
        Assert.Equal("Test Venue", conference.Location.Name?.Value);
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void Create_WithoutTimeAndLocationDetails_OnlyNameIsRequired()
    {
        // Act
        var conference = ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("Name Only Conference"),
            null,
            new Location(null, new Address(null, null, null, null, null)),
            new OrganizerId(GuidV7.NewGuid())
        );

        // Assert
        Assert.Equal("Name Only Conference", conference.Name.Value);
        Assert.Null(conference.ConferenceTime);
        Assert.Null(conference.Location.Name);
        Assert.Equal(new Address(null, null, null, null, null), conference.Location.Address);
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
    }

    [Fact]
    public void LoadFromHistory_ConferenceCreatedWithoutTimeAndLocation_LeavesThemEmpty()
    {
        // Arrange
        var created = ConferenceAggregate
            .Create(
                new ConferenceId(GuidV7.NewGuid()),
                new Text("Name Only Conference"),
                null,
                new Location(null, new Address(null, null, null, null, null)),
                new OrganizerId(GuidV7.NewGuid())
            )
            .GetUncommittedEvents();

        // Act
        var replayed = ConferenceAggregate.LoadFromHistory(created);

        // Assert
        Assert.Null(replayed.ConferenceTime);
        Assert.Null(replayed.Location.Name);
        Assert.Equal(new Address(null, null, null, null, null), replayed.Location.Address);
    }

    [Fact]
    public void LoadFromHistory_EventWithOnlyOneOfStartAndEnd_LeavesTimeEmpty()
    {
        // Arrange - events written by older versions can carry a start without an end
        var id = Guid.CreateVersion7();
        var created = new ConferenceCreatedEvent(
            id,
            DateTimeOffset.UtcNow,
            "Conference",
            DateTimeOffset.UtcNow,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            Guid.CreateVersion7(),
            nameof(ConferenceStatus.Draft)
        );
        var updated = new ConferenceDetailsUpdatedEvent(
            id,
            DateTimeOffset.UtcNow,
            "Conference",
            null,
            DateTimeOffset.UtcNow,
            null,
            null,
            null,
            null,
            null,
            null
        );

        // Act
        var afterCreated = ConferenceAggregate.LoadFromHistory([created]);
        var afterUpdated = ConferenceAggregate.LoadFromHistory([created, updated]);

        // Assert
        Assert.Null(afterCreated.ConferenceTime);
        Assert.Null(afterUpdated.ConferenceTime);
    }

    [Fact]
    public void UpdateDetails_WithoutTimeAndLocationDetails_ClearsThem()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act
        conference.UpdateDetails(
            new Text("Name Only Conference"),
            null,
            new Location(null, new Address(null, null, null, null, null))
        );

        // Assert
        Assert.Equal("Name Only Conference", conference.Name.Value);
        Assert.Null(conference.ConferenceTime);
        Assert.Null(conference.Location.Name);
    }

    public static TheoryData<string> IncompleteDetails =>
        new() { "time", "locationName", "street", "city", "state", "postalCode", "country" };

    [Theory]
    [MemberData(nameof(IncompleteDetails))]
    public void ChangeStatus_FromDraftWithIncompleteDetails_ThrowsDomainException(string missing)
    {
        // Arrange
        var conference = CreateConferenceMissing(missing);
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), 45);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.CallForSpeakers)
        );
        Assert.Contains("complete the conference details", exception.Message);
        Assert.Contains("CallForSpeakers", exception.Message);
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
    }

    [Fact]
    public void ChangeStatus_FromDraftWithCompleteDetails_Succeeds()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), 45);

        // Act
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Assert
        Assert.Equal(ConferenceStatus.CallForSpeakers, conference.Status);
    }

    [Fact]
    public void ChangeStatus_AfterDraftWithIncompleteDetails_IsNotBlocked()
    {
        // Arrange - a conference that already left Draft before details became mandatory
        var created = new ConferenceCreatedEvent(
            Guid.CreateVersion7(),
            DateTimeOffset.UtcNow,
            "Legacy Conference",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            Guid.CreateVersion7(),
            nameof(ConferenceStatus.CallForSpeakers)
        );
        var conference = ConferenceAggregate.LoadFromHistory([created]);

        // Act
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Assert
        Assert.Equal(ConferenceStatus.CallForSpeakersClosed, conference.Status);
    }

    [Fact]
    public void Create_RaisesConferenceCreatedEvent()
    {
        // Act
        var conference = CreateValidConference();

        // Assert
        var events = conference.GetUncommittedEvents();
        var createdEvent = Assert.Single(events);
        Assert.IsType<ConferenceCreatedEvent>(createdEvent);
    }

    [Fact]
    public void Rename_ValidName_UpdatesName()
    {
        // Arrange
        var conference = CreateValidConference();
        var newName = new Text("Renamed Conference");

        // Act
        conference.Rename(newName);

        // Assert
        Assert.Equal(newName, conference.Name);
    }

    [Fact]
    public void Rename_RaisesConferenceRenamedEvent()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act
        conference.Rename(new Text("Renamed Conference"));

        // Assert
        var events = conference.GetUncommittedEvents();
        Assert.Equal(2, events.Count);
        Assert.IsType<ConferenceRenamedEvent>(events[1]);
    }

    [Fact]
    public void ChangeStatus_ValidStatus_UpdatesStatus()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);

        // Act
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Assert
        Assert.Equal(ConferenceStatus.CallForSpeakers, conference.Status);
    }

    [Fact]
    public void ChangeStatus_RaisesConferenceStatusChangedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);

        // Act
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Assert
        var events = conference.GetUncommittedEvents();
        Assert.Equal(3, events.Count);
        Assert.IsType<ConferenceStatusChangedEvent>(events[2]);
    }

    [Fact]
    public void ChangeStatus_MultipleChanges_UpdatesStatusCorrectly()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Add and accept a talk, schedule it
        var talkId = new TalkId(GuidV7.NewGuid());
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );
        var room = conference.Rooms.First(r => r.Id == roomId);
        conference.AssignTalkToRoom(talkId, room.Id);

        // Act - the first ChangeStatus call is a same-status no-op, since the conference is
        // already CallForSpeakers from the Arrange step above.
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Assert
        Assert.Equal(ConferenceStatus.ProgramPublished, conference.Status);
    }

    [Fact]
    public void ChangeStatus_ToCallForSpeakersWithoutTalkTypes_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.CallForSpeakers)
        );
        Assert.Contains("cannot be changed to 'CallForSpeakers'", exception.Message);
        Assert.Contains("without defined talk types", exception.Message);
    }

    [Fact]
    public void ChangeStatus_ToProgramPublishedWithoutAcceptedTalks_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.ProgramPublished)
        );
        Assert.Contains("cannot be changed to 'ProgramPublished'", exception.Message);
        Assert.Contains("without at least one accepted talk", exception.Message);
    }

    [Fact]
    public void ChangeStatus_ToProgramPublishedWithUnscheduledTalks_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);

        // Act & Assert - Talk accepted but not scheduled
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.ProgramPublished)
        );
        Assert.Contains("cannot be changed to 'ProgramPublished'", exception.Message);
        Assert.Contains(
            "All accepted talks must have a room and time slot assigned",
            exception.Message
        );
    }

    [Fact]
    public void ChangeStatus_ToProgramPublishedWithoutRoomAssignment_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );

        // Act & Assert - Talk scheduled but no room assigned
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.ProgramPublished)
        );
        Assert.Contains("cannot be changed to 'ProgramPublished'", exception.Message);
        Assert.Contains(
            "All accepted talks must have a room and time slot assigned",
            exception.Message
        );
    }

    [Fact]
    public void ChangeStatus_FromProgramPublished_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );
        var room = conference.Rooms.First(r => r.Id == roomId);
        conference.AssignTalkToRoom(talkId, room.Id);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Act & Assert - Cannot rollback from ProgramPublished
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed)
        );
        Assert.Contains("cannot be changed back from 'ProgramPublished'", exception.Message);
    }

    [Fact]
    public void ChangeStatus_FromCallForSpeakersToDraftWithSubmittedTalks_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);

        // Act & Assert - Cannot rollback to Draft when talks submitted
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.Draft)
        );
        Assert.Contains("cannot be changed back to 'Draft'", exception.Message);
        Assert.Contains("when talks have already been submitted", exception.Message);
    }

    [Fact]
    public void ChangeStatus_FromCallForSpeakersClosedToDraft_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act & Assert - Rollbacks only go one step at a time, even without submitted talks
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.Draft)
        );
        Assert.Contains("one step at a time", exception.Message);
        Assert.Equal(ConferenceStatus.CallForSpeakersClosed, conference.Status);
    }

    [Fact]
    public void ChangeStatus_FromCallForSpeakersClosedToCallForSpeakersToDraft_WithoutTalks_Succeeds()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act - Going back step by step
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ChangeStatus(ConferenceStatus.Draft);

        // Assert
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
    }

    [Fact]
    public void ChangeStatus_BackToCallForSpeakersThenDraftWithSubmittedTalks_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.SubmitTalk(new TalkId(GuidV7.NewGuid()), talkTypeId);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Act & Assert - The step-by-step route does not bypass the talks rule
        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.Draft)
        );
        Assert.Contains("when talks have already been submitted", exception.Message);
    }

    [Fact]
    public void ChangeStatus_FromCallForSpeakersToDraftWithoutTalks_Succeeds()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Act - Rollback to Draft is allowed when no talks submitted
        conference.ChangeStatus(ConferenceStatus.Draft);

        // Assert
        Assert.Equal(ConferenceStatus.Draft, conference.Status);
    }

    [Fact]
    public void ChangeStatus_FromCallForSpeakersClosedToCallForSpeakers_Succeeds()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act - Reopening Call for Speakers is allowed
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Assert
        Assert.Equal(ConferenceStatus.CallForSpeakers, conference.Status);
    }

    [Fact]
    public void IsAcceptingTalkSubmissions_WhenDraft_ReturnsFalse()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act & Assert
        Assert.False(conference.IsAcceptingTalkSubmissions());
    }

    [Fact]
    public void IsAcceptingTalkSubmissions_WhenCallForSpeakers_ReturnsTrue()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Act & Assert
        Assert.True(conference.IsAcceptingTalkSubmissions());
    }

    [Fact]
    public void SubmitTalk_AddsTalkWithSubmittedStatus()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());

        // Act
        conference.SubmitTalk(talkId, talkTypeId);

        // Assert
        var talk = Assert.Single(conference.Talks);
        Assert.Equal(talkId, talk.Id);
        Assert.Equal(TalkStatus.Submitted, talk.Status);
    }

    [Fact]
    public void SubmitTalk_RaisesTalkSubmissionRegisteredEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId);

        // Assert
        var events = conference.GetUncommittedEvents();
        Assert.IsType<TalkSubmissionRegisteredEvent>(Assert.Single(events));
    }

    [Fact]
    public void SubmitTalk_WhenNotAcceptingSubmissions_DoesNotAddTalk()
    {
        // Arrange - conference is still in Draft status
        var conference = CreateValidConference();
        var talkId = new TalkId(GuidV7.NewGuid());
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());

        // Act
        conference.SubmitTalk(talkId, talkTypeId);

        // Assert
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_WhenNotAcceptingSubmissions_RaisesTalkSubmissionRejectedEvent()
    {
        // Arrange - conference is still in Draft status
        var conference = CreateValidConference();
        var talkId = new TalkId(GuidV7.NewGuid());
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId);

        // Assert
        var events = conference.GetUncommittedEvents();
        var rejectedEvent = Assert.IsType<TalkSubmissionRejectedEvent>(Assert.Single(events));
        Assert.Equal(talkId.Value.Value, rejectedEvent.TalkId);
        Assert.Contains("Draft", rejectedEvent.Reason);
    }

    [Fact]
    public void SubmitTalk_UnknownTalkType_RaisesTalkSubmissionRejectedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        var unknownTalkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.ClearUncommittedEvents();

        // Act - talk types belong to the conference, so it is the conference that rejects one
        // it does not offer.
        conference.SubmitTalk(talkId, unknownTalkTypeId);

        // Assert
        var rejectedEvent = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(talkId.Value.Value, rejectedEvent.TalkId);
        Assert.Contains("not offered", rejectedEvent.Reason);
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_SameTalkTwice_RaisesTalkSubmissionRejectedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId);

        // Assert
        var rejectedEvent = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Contains("already been submitted", rejectedEvent.Reason);
        Assert.Single(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_WithOneOfSeveralTalkTypes_RegistersTheSubmission()
    {
        // Arrange - a conference usually offers more than one format, and a submission only has
        // to match one of them.
        var conference = CreateValidConference();
        var shortTalkTypeId = new TalkTypeId(GuidV7.NewGuid());
        var longTalkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(shortTalkTypeId, new Text("Lightning Talk"), 15);
        conference.DefineTalkType(longTalkTypeId, new Text("Deep Dive"), 90);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, longTalkTypeId);

        // Assert
        var registeredEvent = Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(longTalkTypeId.Value.Value, registeredEvent.TalkTypeId);
    }

    [Fact]
    public void SubmitTalk_RecordsTheTalkTypeItWasSubmittedFor()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId);

        // Assert
        var registeredEvent = Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(talkId.Value.Value, registeredEvent.TalkId);
        Assert.Equal(talkTypeId.Value.Value, registeredEvent.TalkTypeId);
        Assert.Equal(talkTypeId, Assert.Single(conference.Talks).TalkTypeId);
    }

    [Fact]
    public void AcceptTalk_ChangesStatusToAccepted()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);

        // Act
        conference.AcceptTalk(talkId);

        // Assert
        Assert.Equal(TalkStatus.Accepted, conference.Talks[0].Status);
    }

    [Fact]
    public void RejectTalk_ChangesStatusToRejected()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);

        // Act
        conference.RejectTalk(talkId);

        // Assert
        Assert.Equal(TalkStatus.Rejected, conference.Talks[0].Status);
    }

    [Fact]
    public void ScheduleTalk_SetsSlot()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        var slot = new Time(DateTimeOffset.UtcNow.AddHours(1), DateTimeOffset.UtcNow.AddHours(2));

        // Act
        conference.ScheduleTalk(talkId, slot);

        // Assert
        Assert.Equal(slot, conference.Talks[0].Slot);
    }

    [Fact]
    public void AssignTalkToRoom_SetsRoom()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        var room = new Room(new RoomId(GuidV7.NewGuid()), new Text("Room A"));
        conference.AddRoom(room.Id, room.Name);

        // Act
        conference.AssignTalkToRoom(talkId, room.Id);

        // Assert
        Assert.NotNull(conference.Talks[0].Room);
        Assert.Equal(room.Id, conference.Talks[0].Room!.Id);
        Assert.Equal(room.Name, conference.Talks[0].Room!.Name);
    }

    [Fact]
    public void AcceptTalk_RaisesTalkAcceptedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.ClearUncommittedEvents();

        // Act
        conference.AcceptTalk(talkId);

        // Assert
        var events = conference.GetUncommittedEvents();
        var single = Assert.Single(events);
        Assert.IsType<TalkAcceptedEvent>(single);
    }

    [Fact]
    public void RejectTalk_RaisesTalkRejectedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.ClearUncommittedEvents();

        // Act
        conference.RejectTalk(talkId);

        // Assert
        var events = conference.GetUncommittedEvents();
        var single = Assert.Single(events);
        Assert.IsType<TalkRejectedEvent>(single);
    }

    [Fact]
    public void ScheduleTalk_RaisesTalkScheduledEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ClearUncommittedEvents();
        var slot = new Time(DateTimeOffset.UtcNow.AddHours(1), DateTimeOffset.UtcNow.AddHours(2));

        // Act
        conference.ScheduleTalk(talkId, slot);

        // Assert
        var events = conference.GetUncommittedEvents();
        var single = Assert.Single(events);
        Assert.IsType<TalkScheduledEvent>(single);
    }

    [Fact]
    public void AssignTalkToRoom_RaisesTalkAssignedToRoomEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        var room = new Room(new RoomId(GuidV7.NewGuid()), new Text("Room A"));
        conference.AddRoom(room.Id, room.Name);
        conference.ClearUncommittedEvents();

        // Act
        conference.AssignTalkToRoom(talkId, room.Id);

        // Assert
        var events = conference.GetUncommittedEvents();
        var single = Assert.Single(events);
        Assert.IsType<TalkAssignedToRoomEvent>(single);
    }

    [Fact]
    public void AssignTalkToRoom_UnknownRoom_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ClearUncommittedEvents();
        var unknownRoomId = new RoomId(GuidV7.NewGuid());

        // Act & Assert
        var exception = Assert.Throws<NotPartOfConferenceException>(() =>
            conference.AssignTalkToRoom(talkId, unknownRoomId)
        );
        Assert.Contains("does not exist", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void ReplayEvents_RestoresState()
    {
        // Arrange - rename while still Draft (Rename is blocked once CallForSpeakers is reached),
        // then move to CallForSpeakers to submit and accept a talk.
        var conference = CreateValidConference();
        conference.Rename(new Text("Replayed Conference"));
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        var events = conference.GetUncommittedEvents().ToList();

        // Act
        var replayedConference = ConferenceAggregate.LoadFromHistory(events);

        // Assert
        Assert.Equal(conference.Id, replayedConference.Id);
        Assert.Equal(new Text("Replayed Conference"), replayedConference.Name);
        Assert.Equal(conference.Location, replayedConference.Location);
        Assert.Equal(conference.ConferenceTime, replayedConference.ConferenceTime);
        var talk = Assert.Single(replayedConference.Talks);
        Assert.Equal(talkId, talk.Id);
        Assert.Equal(TalkStatus.Accepted, talk.Status);
        Assert.Equal(5, replayedConference.Version);
    }

    [Fact]
    public void DefineTalkType_ValidParameters_AddsTalkType()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        var name = new Text("Workshop");

        // Act
        conference.DefineTalkType(talkTypeId, name, 45);

        // Assert
        var talkType = Assert.Single(conference.TalkTypes);
        Assert.Equal(talkTypeId, talkType.Id);
        Assert.Equal(name, talkType.Name);
        Assert.Equal(45, talkType.DurationInMinutes);
    }

    [Fact]
    public void DefineTalkType_RaisesTalkTypeDefinedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        var name = new Text("Workshop");

        // Act
        conference.DefineTalkType(talkTypeId, name, 45);

        // Assert
        var events = conference.GetUncommittedEvents();
        Assert.Equal(2, events.Count);
        Assert.IsType<TalkTypeDefinedEvent>(events[1]);
    }

    [Fact]
    public void DefineTalkType_DuplicateName_ThrowsException()
    {
        // Arrange
        var conference = CreateValidConference();
        var name = new Text("Workshop");
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), name, 45);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), name, 45)
        );
        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public void DefineTalkType_DuplicateNameDifferentCase_ThrowsException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Workshop"), 45);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("WORKSHOP"), 45)
        );
        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public void RemoveTalkType_ExistingTalkType_RemovesTalkType()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Workshop"), 45);

        // Act
        conference.RemoveTalkType(talkTypeId);

        // Assert
        Assert.Empty(conference.TalkTypes);
    }

    [Fact]
    public void RemoveTalkType_RaisesTalkTypeRemovedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Workshop"), 45);

        // Act
        conference.RemoveTalkType(talkTypeId);

        // Assert
        var events = conference.GetUncommittedEvents();
        Assert.Equal(3, events.Count);
        Assert.IsType<TalkTypeRemovedEvent>(events[2]);
    }

    [Fact]
    public void RemoveTalkType_NonExistingTalkType_ThrowsException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());

        // Act & Assert
        var exception = Assert.Throws<NotPartOfConferenceException>(() =>
            conference.RemoveTalkType(talkTypeId)
        );
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public void DefineTalkType_WhenStatusIsCallForSpeakers_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Existing"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("NewTalkType"), 60)
        );
        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains("CallForSpeakers", exception.Message);
    }

    [Fact]
    public void DefineTalkType_WhenStatusIsCallForSpeakersClosed_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("TalkType"), 45)
        );
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void DefineTalkType_WhenStatusIsProgramPublished_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Add and accept a talk, schedule it
        var talkId = new TalkId(GuidV7.NewGuid());
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );
        var room = conference.Rooms.First(r => r.Id == roomId);
        conference.AssignTalkToRoom(talkId, room.Id);

        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("TalkType"), 45)
        );
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void RemoveTalkType_WhenStatusIsCallForSpeakers_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Workshop"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.RemoveTalkType(talkTypeId));
        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains("CallForSpeakers", exception.Message);
    }

    [Fact]
    public void RemoveTalkType_WhenStatusIsCallForSpeakersClosed_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Workshop"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.RemoveTalkType(talkTypeId));
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void RemoveTalkType_WhenStatusIsProgramPublished_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Workshop"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Add and accept a talk, schedule it
        var talkId = new TalkId(GuidV7.NewGuid());
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );
        var room = conference.Rooms.First(r => r.Id == roomId);
        conference.AssignTalkToRoom(talkId, room.Id);

        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.RemoveTalkType(talkTypeId));
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void LoadFromHistory_WithTalkTypeEvents_ReconstructsCorrectly()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Workshop"), 45);
        var events = conference.GetUncommittedEvents();

        // Act
        var replayedConference = ConferenceAggregate.LoadFromHistory(events);

        // Assert
        var talkType = Assert.Single(replayedConference.TalkTypes);
        Assert.Equal(talkTypeId, talkType.Id);
        Assert.Equal(new Text("Workshop"), talkType.Name);
        Assert.Equal(45, talkType.DurationInMinutes);
    }

    [Fact]
    public void Rename_WhenStatusIsCallForSpeakers_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.Rename(new Text("New Name"))
        );
        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains("CallForSpeakers", exception.Message);
    }

    [Fact]
    public void Rename_WhenStatusIsCallForSpeakersClosed_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.Rename(new Text("New Name"))
        );
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void Rename_WhenStatusIsProgramPublished_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        // Add and accept a talk, schedule it
        var talkId = new TalkId(GuidV7.NewGuid());
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );
        var room = conference.Rooms.First(r => r.Id == roomId);
        conference.AssignTalkToRoom(talkId, room.Id);

        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.Rename(new Text("New Name"))
        );
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void UpdateDetails_WhenStatusIsDraft_UpdatesDetails()
    {
        // Arrange
        var conference = CreateValidConference();
        var newName = new Text("Updated Conference");
        var newTime = new Time(
            DateTimeOffset.UtcNow.AddDays(40),
            DateTimeOffset.UtcNow.AddDays(42)
        );
        var newLocation = new Location(
            new Text("Updated Venue"),
            new Address("456 New St", "New City", "CA", "90001", "US")
        );

        // Act
        conference.UpdateDetails(newName, newTime, newLocation);

        // Assert
        Assert.Equal(newName, conference.Name);
        Assert.Equal(newTime, conference.ConferenceTime);
        Assert.Equal(newLocation, conference.Location);
    }

    [Fact]
    public void UpdateDetails_WhenStatusIsCallForSpeakers_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var newName = new Text("Updated Conference");
        var newTime = new Time(
            DateTimeOffset.UtcNow.AddDays(40),
            DateTimeOffset.UtcNow.AddDays(42)
        );
        var newLocation = new Location(
            new Text("Updated Venue"),
            new Address("456 New St", "New City", "CA", "90001", "US")
        );

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(newName, newTime, newLocation)
        );
        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains("CallForSpeakers", exception.Message);
    }

    [Fact]
    public void UpdateDetails_WhenStatusIsCallForSpeakersClosed_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        var newName = new Text("Updated Conference");
        var newTime = new Time(
            DateTimeOffset.UtcNow.AddDays(40),
            DateTimeOffset.UtcNow.AddDays(42)
        );
        var newLocation = new Location(
            new Text("Updated Venue"),
            new Address("456 New St", "New City", "CA", "90001", "US")
        );

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(newName, newTime, newLocation)
        );
        Assert.Contains("cannot be edited", exception.Message);
    }

    [Fact]
    public void ChangeStatus_SameStatusAsCurrentProgramPublished_Succeeds()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                DateTimeOffset.UtcNow.AddDays(30).AddHours(9),
                DateTimeOffset.UtcNow.AddDays(30).AddHours(10)
            )
        );
        var room = conference.Rooms.First(r => r.Id == roomId);
        conference.AssignTalkToRoom(talkId, room.Id);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Act - changing to the same status is always a no-op, even from ProgramPublished
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Assert
        Assert.Equal(ConferenceStatus.ProgramPublished, conference.Status);
    }

    [Fact]
    public void ChangeStatus_SameStatusOnReconstructedProgramPublishedWithoutTalks_Succeeds()
    {
        // Arrange - reconstruct a conference directly in ProgramPublished status without ever
        // satisfying the accepted/scheduled-talks invariant that normally guards that transition.
        var createdEvent = new ConferenceCreatedEvent(
            GuidV7.NewGuid(),
            DateTimeOffset.UtcNow,
            "Test Conference",
            DateTimeOffset.UtcNow.AddDays(30),
            DateTimeOffset.UtcNow.AddDays(32),
            "Test Venue",
            "123 Main St",
            "Springfield",
            "IL",
            "62701",
            "US",
            GuidV7.NewGuid(),
            ConferenceStatus.ProgramPublished.ToString()
        );
        var conference = ConferenceAggregate.LoadFromHistory([createdEvent]);

        // Act - changing to the same status must remain a no-op and must not re-validate
        // invariants that only apply to actual forward transitions.
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        // Assert
        Assert.Equal(ConferenceStatus.ProgramPublished, conference.Status);
    }

    [Fact]
    public void AddRoom_DuplicateName_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"));

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"))
        );
        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public void RemoveRoom_TwoRoomsRemoveSecond_RemovesCorrectRoom()
    {
        // Arrange
        var conference = CreateValidConference();
        var roomAId = new RoomId(GuidV7.NewGuid());
        var roomBId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomAId, new Text("Room A"));
        conference.AddRoom(roomBId, new Text("Room B"));

        // Act
        conference.RemoveRoom(roomBId);

        // Assert
        var remainingRoom = Assert.Single(conference.Rooms);
        Assert.Equal(roomAId, remainingRoom.Id);
    }

    [Fact]
    public void RemoveRoom_NonExistingRoom_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var conference = CreateValidConference();
        var roomId = new RoomId(GuidV7.NewGuid());

        // Act & Assert
        var exception = Assert.Throws<NotPartOfConferenceException>(() =>
            conference.RemoveRoom(roomId)
        );
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public void RemoveRoom_RaisesRoomRemovedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.ClearUncommittedEvents();

        // Act
        conference.RemoveRoom(roomId);

        // Assert
        var events = conference.GetUncommittedEvents();
        var single = Assert.Single(events);
        Assert.IsType<RoomRemovedEvent>(single);
    }

    [Fact]
    public void AcceptTalk_UnknownTalkId_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var conference = CreateValidConference();
        var unknownTalkId = new TalkId(GuidV7.NewGuid());

        // Act & Assert
        Assert.Throws<NotPartOfConferenceException>(() => conference.AcceptTalk(unknownTalkId));
    }

    [Fact]
    public void LoadFromHistory_RoomRemovedEventForUnknownRoom_ThrowsInvalidOperationException()
    {
        // Arrange
        var conference = CreateValidConference();
        var createdEvent = Assert.Single(conference.GetUncommittedEvents());
        var roomRemovedEvent = new RoomRemovedEvent(
            createdEvent.AggregateId,
            DateTimeOffset.UtcNow,
            GuidV7.NewGuid()
        );

        // Act & Assert - replaying a removal for a room that was never added is an inconsistent
        // event stream and must fail loudly rather than silently do nothing.
        Assert.Throws<InvalidOperationException>(() =>
            ConferenceAggregate.LoadFromHistory([createdEvent, roomRemovedEvent])
        );
    }

    [Fact]
    public void LoadFromHistory_TalkTypeRemovedEventForUnknownTalkType_ThrowsInvalidOperationException()
    {
        // Arrange
        var conference = CreateValidConference();
        var createdEvent = Assert.Single(conference.GetUncommittedEvents());
        var talkTypeRemovedEvent = new TalkTypeRemovedEvent(
            createdEvent.AggregateId,
            DateTimeOffset.UtcNow,
            GuidV7.NewGuid()
        );

        // Act & Assert - replaying a removal for a talk type that was never defined is an
        // inconsistent event stream and must fail loudly rather than silently do nothing.
        Assert.Throws<InvalidOperationException>(() =>
            ConferenceAggregate.LoadFromHistory([createdEvent, talkTypeRemovedEvent])
        );
    }

    private static ConferenceAggregate CreateConferenceMissing(string missing)
    {
        string? Part(string name, string value) => name == missing ? null : value;

        var time =
            missing == "time"
                ? null
                : new Time(DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(32));
        var venueName = Part("locationName", "Test Venue");
        var location = new Location(
            venueName is null ? null : new Text(venueName),
            new Address(
                Part("street", "123 Main St"),
                Part("city", "Springfield"),
                Part("state", "IL"),
                Part("postalCode", "62701"),
                Part("country", "US")
            )
        );

        return ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("Test Conference"),
            time,
            location,
            new OrganizerId(GuidV7.NewGuid())
        );
    }

    [Fact]
    public void Delete_WhenDraftWithoutSubmissions_MarksConferenceDeletedAndRaisesEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.ClearUncommittedEvents();

        // Act
        conference.Delete();

        // Assert
        Assert.True(conference.IsDeleted);
        var deleted = Assert.IsType<ConferenceDeletedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(conference.Id.Value.Value, deleted.AggregateId);
    }

    [Fact]
    public void Create_ConferenceIsNotDeleted()
    {
        Assert.False(CreateValidConference().IsDeleted);
    }

    [Fact]
    public void Delete_AfterDefiningTalkTypesAndRooms_Succeeds()
    {
        // Setting a draft up does not make it undeletable; only submissions do.
        var conference = CreateValidConference();
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), 45);
        conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"));

        conference.Delete();

        Assert.True(conference.IsDeleted);
    }

    [Theory]
    [InlineData(ConferenceStatus.CallForSpeakers)]
    [InlineData(ConferenceStatus.CallForSpeakersClosed)]
    [InlineData(ConferenceStatus.ProgramPublished)]
    public void Delete_WhenNotDraft_ThrowsDomainException(ConferenceStatus status)
    {
        // Arrange - reconstructed directly in the status under test, so no transition rules apply
        var conference = ConferenceAggregate.LoadFromHistory([CreatedEvent(status)]);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(conference.Delete);
        Assert.Contains("cannot be deleted", exception.Message);
        Assert.Contains(status.ToString(), exception.Message);
        Assert.False(conference.IsDeleted);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void Delete_WhenATalkWasSubmitted_ThrowsDomainException()
    {
        // Arrange - a conference only registers submissions while the call for speakers is open
        // and cannot go back to Draft afterwards, so a draft that holds a submission can only be
        // reconstructed from its history. Delete must still refuse it.
        var created = CreatedEvent(ConferenceStatus.Draft);
        var submitted = new TalkSubmissionRegisteredEvent(
            created.AggregateId,
            DateTimeOffset.UtcNow,
            GuidV7.NewGuid(),
            GuidV7.NewGuid()
        );
        var conference = ConferenceAggregate.LoadFromHistory([created, submitted]);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(conference.Delete);
        Assert.Contains("talks have already been submitted", exception.Message);
        Assert.False(conference.IsDeleted);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void Delete_Twice_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.Delete();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(conference.Delete);
        Assert.Contains("already been deleted", exception.Message);
    }

    [Fact]
    public void LoadFromHistory_ConferenceDeleted_RestoresDeletedState()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.Delete();

        // Act
        var replayed = ConferenceAggregate.LoadFromHistory(conference.GetUncommittedEvents());

        // Assert
        Assert.True(replayed.IsDeleted);
        Assert.Equal(1, replayed.Version);
    }

    [Fact]
    public void ConferenceDeletedEvent_Constructor_InitializesProperties()
    {
        Guid aggregateId = GuidV7.NewGuid();
        var occurredAt = DateTimeOffset.UtcNow;

        var @event = new ConferenceDeletedEvent(aggregateId, occurredAt);

        Assert.Equal(aggregateId, @event.AggregateId);
        Assert.Equal(occurredAt, @event.OccurredAt);
    }

    private static ConferenceCreatedEvent CreatedEvent(ConferenceStatus status) =>
        new(
            GuidV7.NewGuid(),
            DateTimeOffset.UtcNow,
            "Test Conference",
            DateTimeOffset.UtcNow.AddDays(30),
            DateTimeOffset.UtcNow.AddDays(32),
            "Test Venue",
            "123 Main St",
            "Springfield",
            "IL",
            "62701",
            "US",
            GuidV7.NewGuid(),
            status.ToString()
        );

    [Fact]
    public void AddTimeSlot_ValidPeriod_AddsTimeSlot()
    {
        // Arrange
        var conference = CreateValidConference();
        var timeSlotId = new TimeSlotId(GuidV7.NewGuid());
        var period = NineToTen();

        // Act
        conference.AddTimeSlot(timeSlotId, period);

        // Assert
        var timeSlot = Assert.Single(conference.TimeSlots);
        Assert.Equal(timeSlotId, timeSlot.Id);
        Assert.Equal(period, timeSlot.Period);
    }

    [Fact]
    public void AddTimeSlot_RaisesTimeSlotAddedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var timeSlotId = new TimeSlotId(GuidV7.NewGuid());
        var period = NineToTen();
        conference.ClearUncommittedEvents();

        // Act
        conference.AddTimeSlot(timeSlotId, period);

        // Assert
        var raised = Assert.IsType<TimeSlotAddedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal((Guid)conference.Id.Value, raised.AggregateId);
        Assert.Equal((Guid)timeSlotId.Value, raised.TimeSlotId);
        Assert.Equal(period.Start, raised.SlotStart);
        Assert.Equal(period.End, raised.SlotEnd);
    }

    [Fact]
    public void AddTimeSlot_EndEqualsStart_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var start = DateTimeOffset.UtcNow.AddDays(30).AddHours(9);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), new Time(start, start))
        );
        Assert.Contains("must end after it starts", exception.Message);
        Assert.Empty(conference.TimeSlots);
    }

    [Fact]
    public void AddTimeSlot_SamePeriodTwice_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), NineToTen());

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), NineToTen())
        );
        Assert.Contains("already exists", exception.Message);
        Assert.Single(conference.TimeSlots);
    }

    [Fact]
    public void AddTimeSlot_DifferentPeriods_AddsBoth()
    {
        // Arrange
        var conference = CreateValidConference();
        var first = NineToTen();
        var second = new Time(first.End, first.End.AddHours(1));
        var sameStartOtherEnd = new Time(first.Start, first.End.AddMinutes(30));

        // Act
        conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), first);
        conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), second);
        conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), sameStartOtherEnd);

        // Assert
        Assert.Equal(3, conference.TimeSlots.Count);
    }

    [Fact]
    public void RemoveTimeSlot_TwoTimeSlotsRemoveSecond_RemovesCorrectTimeSlot()
    {
        // Arrange
        var conference = CreateValidConference();
        var first = NineToTen();
        var firstId = new TimeSlotId(GuidV7.NewGuid());
        var secondId = new TimeSlotId(GuidV7.NewGuid());
        conference.AddTimeSlot(firstId, first);
        conference.AddTimeSlot(secondId, new Time(first.End, first.End.AddHours(1)));

        // Act
        conference.RemoveTimeSlot(secondId);

        // Assert
        var remaining = Assert.Single(conference.TimeSlots);
        Assert.Equal(firstId, remaining.Id);
    }

    [Fact]
    public void RemoveTimeSlot_RaisesTimeSlotRemovedEvent()
    {
        // Arrange
        var conference = CreateValidConference();
        var timeSlotId = new TimeSlotId(GuidV7.NewGuid());
        conference.AddTimeSlot(timeSlotId, NineToTen());
        conference.ClearUncommittedEvents();

        // Act
        conference.RemoveTimeSlot(timeSlotId);

        // Assert
        var raised = Assert.IsType<TimeSlotRemovedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal((Guid)conference.Id.Value, raised.AggregateId);
        Assert.Equal((Guid)timeSlotId.Value, raised.TimeSlotId);
    }

    [Fact]
    public void RemoveTimeSlot_NonExistingTimeSlot_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act & Assert
        var exception = Assert.Throws<NotPartOfConferenceException>(() =>
            conference.RemoveTimeSlot(new TimeSlotId(GuidV7.NewGuid()))
        );
        Assert.Contains("does not exist", exception.Message);
    }

    [Fact]
    public void RemoveTimeSlot_WithScheduledTalk_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 60);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        var timeSlotId = new TimeSlotId(GuidV7.NewGuid());
        var period = NineToTen();
        conference.AddTimeSlot(timeSlotId, period);
        conference.ScheduleTalk(talkId, new Time(period.Start, period.End));

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.RemoveTimeSlot(timeSlotId));
        Assert.Contains("scheduled talks", exception.Message);
        Assert.Single(conference.TimeSlots);
    }

    [Fact]
    public void RemoveTimeSlot_WithTalkInOtherTimeSlot_RemovesTimeSlot()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 60);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId);
        conference.AcceptTalk(talkId);
        var first = NineToTen();
        var second = new Time(first.End, first.End.AddHours(1));
        var firstId = new TimeSlotId(GuidV7.NewGuid());
        var secondId = new TimeSlotId(GuidV7.NewGuid());
        conference.AddTimeSlot(firstId, first);
        conference.AddTimeSlot(secondId, second);
        conference.ScheduleTalk(talkId, second);

        // Act
        conference.RemoveTimeSlot(firstId);

        // Assert
        var remaining = Assert.Single(conference.TimeSlots);
        Assert.Equal(secondId, remaining.Id);
    }

    [Fact]
    public void LoadFromHistory_WithTimeSlotEvents_ReconstructsCorrectly()
    {
        // Arrange
        var conference = CreateValidConference();
        var keptId = new TimeSlotId(GuidV7.NewGuid());
        var removedId = new TimeSlotId(GuidV7.NewGuid());
        var kept = NineToTen();
        conference.AddTimeSlot(keptId, kept);
        conference.AddTimeSlot(removedId, new Time(kept.End, kept.End.AddHours(1)));
        conference.RemoveTimeSlot(removedId);

        // Act
        var restored = ConferenceAggregate.LoadFromHistory(conference.GetUncommittedEvents());

        // Assert
        var timeSlot = Assert.Single(restored.TimeSlots);
        Assert.Equal(keptId, timeSlot.Id);
        Assert.Equal(kept, timeSlot.Period);
    }

    private static Time NineToTen() =>
        new(
            new DateTimeOffset(2027, 5, 18, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 5, 18, 10, 0, 0, TimeSpan.Zero)
        );

    private static ConferenceAggregate CreateValidConference()
    {
        var id = new ConferenceId(GuidV7.NewGuid());
        var name = new Text("Test Conference");
        var time = new Time(DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow.AddDays(32));
        var location = new Location(
            new Text("Test Venue"),
            new Address("123 Main St", "Springfield", "IL", "62701", "US")
        );
        var organizerId = new OrganizerId(GuidV7.NewGuid());

        return ConferenceAggregate.Create(id, name, time, location, organizerId);
    }
}
