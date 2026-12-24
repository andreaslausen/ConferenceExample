namespace ConferenceExample.Conference.Domain.UnitTests;

using System.Text.Json;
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
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    // "Today" for the fixtures dated in May 2027: fixed, so they stay valid as time passes.
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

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
            new OrganizerId(GuidV7.NewGuid()),
            Today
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
                new OrganizerId(GuidV7.NewGuid()),
                Today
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
            new Location(null, new Address(null, null, null, null, null)),
            Today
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            talkTypeId,
            Now,
            new SubmissionVersion(1)
        );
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

        // Assert
        var events = conference.GetUncommittedEvents();
        var rejectedEvent = Assert.IsType<TalkSubmissionRejectedEvent>(Assert.Single(events));
        Assert.Equal(talkId.Value.Value, rejectedEvent.TalkId);
        Assert.Contains("Draft", rejectedEvent.Reason);
        Assert.Equal("NotAcceptingSubmissions", rejectedEvent.ReasonCode);
    }

    [Fact]
    public void TalkSubmissionRejectedEvent_StoredWithoutReasonCode_HasNone()
    {
        // Events stored before the code existed carry only the explanation.
        var rejected = new TalkSubmissionRejectedEvent(
            Guid.CreateVersion7(),
            DateTimeOffset.UtcNow,
            Guid.CreateVersion7(),
            "Conference is not accepting talk submissions."
        );

        Assert.Null(rejected.ReasonCode);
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
        conference.SubmitTalk(talkId, unknownTalkTypeId, Now, new SubmissionVersion(1));

        // Assert
        var rejectedEvent = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(talkId.Value.Value, rejectedEvent.TalkId);
        Assert.Contains("not offered", rejectedEvent.Reason);
        Assert.Equal("TalkTypeNotOffered", rejectedEvent.ReasonCode);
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(2));

        // Assert
        var rejectedEvent = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Contains("already been submitted", rejectedEvent.Reason);
        Assert.Equal("AlreadySubmitted", rejectedEvent.ReasonCode);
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
        conference.SubmitTalk(talkId, longTalkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        var slot = NineToTen();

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ClearUncommittedEvents();
        var slot = NineToTen();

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
        conference.UpdateDetails(newName, newTime, newLocation, Now);

        // Assert
        Assert.Equal(newName, conference.Name);
        Assert.Equal(newTime, conference.ConferenceTime);
        Assert.Equal(newLocation, conference.Location);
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, NineToTen());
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
            new OrganizerId(GuidV7.NewGuid()),
            Now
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
        var start = NineToTen().Start;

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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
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

    // ── Planning rules: which talks may be scheduled where ──────────────────────────────────────

    [Fact]
    public void ScheduleTalk_SubmittedTalk_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, accept: false);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], NineToTen())
        );
        Assert.Contains("Only accepted talks", exception.Message);
        Assert.Contains("'Submitted'", exception.Message);
        Assert.Null(conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_RejectedTalk_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        conference.RejectTalk(talkIds[0]);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], NineToTen())
        );
        Assert.Contains("'Rejected'", exception.Message);
    }

    [Fact]
    public void ScheduleTalk_UnknownTalk_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var (conference, _, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<NotPartOfConferenceException>(() =>
            conference.ScheduleTalk(new TalkId(GuidV7.NewGuid()), NineToTen())
        );
    }

    [Fact]
    public void ScheduleTalk_OnTheLastConferenceDay_Succeeds()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        var slot = new Time(At(19, 9), At(19, 10));

        // Act
        conference.ScheduleTalk(talkIds[0], slot);

        // Assert
        Assert.Equal(slot, conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_TheDayBeforeTheConference_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], new Time(At(17, 9), At(17, 10)))
        );
        Assert.Contains("within the days of the conference", exception.Message);
        Assert.Null(conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_TheDayAfterTheConference_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], new Time(At(20, 9), At(20, 10)))
        );
    }

    [Fact]
    public void ScheduleTalk_StartingBeforeTheConference_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], new Time(At(17, 23), At(18, 1)))
        );
    }

    [Fact]
    public void ScheduleTalk_EndingAfterTheConference_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], new Time(At(19, 23), At(20, 1)))
        );
    }

    [Fact]
    public void ScheduleTalk_ConferenceDaysAreUtcDays_NotTheDaysOfTheGivenOffset()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        var twoHoursBehind = TimeSpan.FromHours(-2);
        // 17 May 23:00 – 18 May 00:00 at UTC-2, i.e. 18 May 01:00 – 02:00 UTC.
        var slot = new Time(
            new DateTimeOffset(2027, 5, 17, 23, 0, 0, twoHoursBehind),
            new DateTimeOffset(2027, 5, 18, 0, 0, 0, twoHoursBehind)
        );

        // Act
        conference.ScheduleTalk(talkIds[0], slot);

        // Assert
        Assert.Equal(slot, conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_ShorterThanTheTalkType_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, talkTypeMinutes: 45);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], new Time(At(18, 9), At(18, 9, 30)))
        );
        Assert.Contains("30 minutes long", exception.Message);
        Assert.Contains("'Talk'", exception.Message);
        Assert.Contains("45 minutes", exception.Message);
        Assert.Null(conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_ExactlyAsLongAsTheTalkType_Succeeds()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, talkTypeMinutes: 45);
        var slot = new Time(At(18, 9), At(18, 9, 45));

        // Act
        conference.ScheduleTalk(talkIds[0], slot);

        // Assert
        Assert.Equal(slot, conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_LongerThanTheTalkType_Succeeds()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, talkTypeMinutes: 45);
        var slot = new Time(At(18, 9), At(18, 11));

        // Act
        conference.ScheduleTalk(talkIds[0], slot);

        // Assert
        Assert.Equal(slot, conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_WithRoom_SchedulesAndAssignsInOneStep()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ClearUncommittedEvents();

        // Act
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);

        // Assert
        var talk = Assert.Single(conference.Talks);
        Assert.Equal(NineToTen(), talk.Slot);
        Assert.Equal(roomIds[0], talk.Room!.Id);
        var events = conference.GetUncommittedEvents();
        Assert.Collection(
            events,
            e => Assert.IsType<TalkScheduledEvent>(e),
            e => Assert.IsType<TalkAssignedToRoomEvent>(e)
        );
    }

    [Fact]
    public void ScheduleTalk_WithoutRoom_KeepsTheRoomTheTalkHas()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ClearUncommittedEvents();
        var later = new Time(At(18, 11), At(18, 12));

        // Act
        conference.ScheduleTalk(talkIds[0], later);

        // Assert
        var talk = Assert.Single(conference.Talks);
        Assert.Equal(later, talk.Slot);
        Assert.Equal(roomIds[0], talk.Room!.Id);
        Assert.IsType<TalkScheduledEvent>(Assert.Single(conference.GetUncommittedEvents()));
    }

    [Fact]
    public void ScheduleTalk_WithUnknownRoom_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<NotPartOfConferenceException>(() =>
            conference.ScheduleTalk(talkIds[0], NineToTen(), new RoomId(GuidV7.NewGuid()))
        );
        Assert.Null(conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_InARoomThatIsTakenAtThatTime_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[1], NineToTen(), roomIds[0])
        );
        Assert.Contains("'Room 1'", exception.Message);
        Assert.Contains("already taken", exception.Message);
        Assert.Null(conference.Talks[1].Slot);
        Assert.Null(conference.Talks[1].Room);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void ScheduleTalk_InARoomThatIsPartlyTaken_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2, talkTypeMinutes: 30);
        conference.ScheduleTalk(talkIds[0], new Time(At(18, 9), At(18, 10)), roomIds[0]);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[1], new Time(At(18, 9, 30), At(18, 10, 30)), roomIds[0])
        );
        Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[1], new Time(At(18, 8, 30), At(18, 9, 30)), roomIds[0])
        );
    }

    [Fact]
    public void ScheduleTalk_InARoomRightAfterAnotherTalk_Succeeds()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        var after = new Time(At(18, 10), At(18, 11));
        var before = new Time(At(18, 8), At(18, 9));

        // Act
        conference.ScheduleTalk(talkIds[1], after, roomIds[0]);
        conference.ScheduleTalk(talkIds[1], before, roomIds[0]);

        // Assert
        Assert.Equal(before, conference.Talks[1].Slot);
    }

    [Fact]
    public void ScheduleTalk_AtTheSameTimeInAnotherRoom_Succeeds()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);

        // Act
        conference.ScheduleTalk(talkIds[1], NineToTen(), roomIds[1]);

        // Assert
        Assert.Equal(roomIds[1], conference.Talks[1].Room!.Id);
    }

    [Fact]
    public void ScheduleTalk_TheSameTalkAgainInItsOwnRoom_IsNotBlockedByItself()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        var overlapping = new Time(At(18, 9, 30), At(18, 10, 30));

        // Act
        conference.ScheduleTalk(talkIds[0], overlapping);

        // Assert
        Assert.Equal(overlapping, conference.Talks[0].Slot);
    }

    [Fact]
    public void ScheduleTalk_WithoutRoomIntoASlotTheTalksRoomIsTakenAt_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        var second = new Time(At(18, 10), At(18, 11));
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[1], second, roomIds[0]);

        // Act & Assert
        Assert.Throws<DomainException>(() => conference.ScheduleTalk(talkIds[1], NineToTen()));
        Assert.Equal(second, conference.Talks[1].Slot);
    }

    [Fact]
    public void ScheduleTalk_MovingToTheSlotAndRoomAnotherTalkLeaves_ChecksTheFinalPosition()
    {
        // Arrange - the second talk sits in room 1 at 10:00; the first moves to 10:00 in room 2.
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        var second = new Time(At(18, 10), At(18, 11));
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[1], second, roomIds[0]);

        // Act
        conference.ScheduleTalk(talkIds[0], second, roomIds[1]);

        // Assert
        Assert.Equal(second, conference.Talks[0].Slot);
        Assert.Equal(roomIds[1], conference.Talks[0].Room!.Id);
    }

    [Fact]
    public void ScheduleTalk_InARoomOnlyARejectedTalkHolds_Succeeds()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.RejectTalk(talkIds[0]);

        // Act
        conference.ScheduleTalk(talkIds[1], NineToTen(), roomIds[0]);

        // Assert
        Assert.Equal(roomIds[0], conference.Talks[1].Room!.Id);
    }

    [Fact]
    public void ScheduleTalk_InARoomWhoseOtherTalkHasNoSlot_Succeeds()
    {
        // Arrange - history that predates the rule: a room was assigned before a slot existed.
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        var restored = ConferenceAggregate.LoadFromHistory(
            conference
                .GetUncommittedEvents()
                .Append(
                    new TalkAssignedToRoomEvent(
                        conference.Id.Value,
                        DateTimeOffset.UtcNow,
                        talkIds[0].Value,
                        roomIds[0].Value,
                        "Room 1"
                    )
                )
        );

        // Act
        restored.ScheduleTalk(talkIds[1], NineToTen(), roomIds[0]);

        // Assert
        Assert.Equal(roomIds[0], restored.Talks[1].Room!.Id);
    }

    [Fact]
    public void AssignTalkToRoom_TalkWithoutSlot_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AssignTalkToRoom(talkIds[0], roomIds[0])
        );
        Assert.Contains("no time slot yet", exception.Message);
        Assert.Null(conference.Talks[0].Room);
    }

    [Fact]
    public void AssignTalkToRoom_SubmittedTalk_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1, accept: false);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AssignTalkToRoom(talkIds[0], roomIds[0])
        );
        Assert.Contains("Only accepted talks", exception.Message);
    }

    [Fact]
    public void AssignTalkToRoom_TalkRejectedAfterScheduling_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen());
        conference.RejectTalk(talkIds[0]);

        // Act & Assert
        Assert.Throws<DomainException>(() => conference.AssignTalkToRoom(talkIds[0], roomIds[0]));
    }

    [Fact]
    public void AssignTalkToRoom_UnknownTalk_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var (conference, _, roomIds) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<NotPartOfConferenceException>(() =>
            conference.AssignTalkToRoom(new TalkId(GuidV7.NewGuid()), roomIds[0])
        );
    }

    [Fact]
    public void AssignTalkToRoom_RoomTakenByAnotherTalkAtThatTime_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[1], NineToTen(), roomIds[1]);

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AssignTalkToRoom(talkIds[1], roomIds[0])
        );
        Assert.Contains("already taken", exception.Message);
        Assert.Equal(roomIds[1], conference.Talks[1].Room!.Id);
    }

    [Fact]
    public void AssignTalkToRoom_FreeRoomAtThatTime_MovesTheTalk()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[1], new Time(At(18, 10), At(18, 11)), roomIds[1]);

        // Act
        conference.AssignTalkToRoom(talkIds[1], roomIds[0]);

        // Assert
        Assert.Equal(roomIds[0], conference.Talks[1].Room!.Id);
    }

    [Fact]
    public void AddTimeSlot_OutsideTheConferenceDays_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AddTimeSlot(
                new TimeSlotId(GuidV7.NewGuid()),
                new Time(At(20, 9), At(20, 10))
            )
        );
        Assert.Contains("within the days of the conference", exception.Message);
        Assert.Empty(conference.TimeSlots);
    }

    [Fact]
    public void AddTimeSlot_OnTheLastConferenceDay_AddsTimeSlot()
    {
        // Arrange
        var conference = CreateValidConference();

        // Act
        conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), new Time(At(19, 9), At(19, 10)));

        // Assert
        Assert.Single(conference.TimeSlots);
    }

    [Fact]
    public void AddTimeSlot_ConferenceWithoutDates_ThrowsDomainException()
    {
        // Arrange
        var conference = ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("Undated Conference"),
            null,
            new Location(null, new Address(null, null, null, null, null)),
            new OrganizerId(GuidV7.NewGuid()),
            Today
        );

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AddTimeSlot(new TimeSlotId(GuidV7.NewGuid()), NineToTen())
        );
        Assert.Contains("no dates yet", exception.Message);
    }

    [Fact]
    public void UnscheduleTalk_ScheduledTalkInARoom_RemovesSlotAndRoom()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ClearUncommittedEvents();

        // Act
        conference.UnscheduleTalk(talkIds[0]);

        // Assert
        var talk = Assert.Single(conference.Talks);
        Assert.Null(talk.Slot);
        Assert.Null(talk.Room);
        Assert.Equal(TalkStatus.Accepted, talk.Status);
        var unscheduled = Assert.IsType<TalkUnscheduledEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal((Guid)conference.Id.Value, unscheduled.AggregateId);
        Assert.Equal((Guid)talkIds[0].Value, unscheduled.TalkId);
    }

    [Fact]
    public void UnscheduleTalk_TalkWithSlotButWithoutRoom_RemovesTheSlot()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen());

        // Act
        conference.UnscheduleTalk(talkIds[0]);

        // Assert
        Assert.Null(conference.Talks[0].Slot);
    }

    [Fact]
    public void UnscheduleTalk_TalkRejectedAfterScheduling_RemovesSlotAndRoom()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.RejectTalk(talkIds[0]);

        // Act
        conference.UnscheduleTalk(talkIds[0]);

        // Assert
        var talk = Assert.Single(conference.Talks);
        Assert.Null(talk.Slot);
        Assert.Null(talk.Room);
        Assert.Equal(TalkStatus.Rejected, talk.Status);
    }

    [Fact]
    public void UnscheduleTalk_TalkWithoutSlot_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        conference.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.UnscheduleTalk(talkIds[0]));
        Assert.Contains("not scheduled", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void UnscheduleTalk_UnknownTalk_ThrowsNotPartOfConferenceException()
    {
        // Arrange
        var (conference, _, _) = CreateConferenceWithTalks(1);

        // Act & Assert
        Assert.Throws<NotPartOfConferenceException>(() =>
            conference.UnscheduleTalk(new TalkId(GuidV7.NewGuid()))
        );
    }

    [Fact]
    public void UnscheduleTalk_FreesTheRoomAndTheTalkCanBeScheduledAgain()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.UnscheduleTalk(talkIds[0]);

        // Act
        conference.ScheduleTalk(talkIds[1], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[0], NineToTen());

        // Assert
        Assert.Equal(NineToTen(), conference.Talks[0].Slot);
        Assert.Null(conference.Talks[0].Room);
        Assert.Equal(roomIds[0], conference.Talks[1].Room!.Id);
    }

    [Fact]
    public void AcceptTalk_WhenProgramIsPublished_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.AcceptTalk(talkIds[2]));
        Assert.Contains("program has been published", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(TalkStatus.Rejected, conference.Talks[2].Status);
    }

    [Fact]
    public void RejectTalk_WhenProgramIsPublished_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.RejectTalk(talkIds[0]));
        Assert.Contains("program has been published", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(TalkStatus.Accepted, conference.Talks[0].Status);
    }

    [Fact]
    public void ScheduleTalk_WhenProgramIsPublished_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();
        var elevenToTwelve = new Time(At(18, 11), At(18, 12));

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.ScheduleTalk(talkIds[0], elevenToTwelve)
        );
        Assert.Contains("program has been published", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(NineToTen(), conference.Talks[0].Slot);
    }

    [Fact]
    public void AssignTalkToRoom_WhenProgramIsPublished_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();
        var otherRoom = conference.Rooms.Last();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            conference.AssignTalkToRoom(talkIds[0], otherRoom.Id)
        );
        Assert.Contains("program has been published", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.NotEqual(otherRoom.Id, conference.Talks[0].Room!.Id);
    }

    [Fact]
    public void UnscheduleTalk_WhenProgramIsPublished_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.UnscheduleTalk(talkIds[0]));
        Assert.Contains("program has been published", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.NotNull(conference.Talks[0].Slot);
    }

    [Fact]
    public void WithdrawTalk_RemovesTheTalkAndRaisesTalkSubmissionWithdrawnEvent()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(2, accept: false);
        conference.ClearUncommittedEvents();
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());

        // Act
        conference.WithdrawTalk(talkIds[0], requestId);

        // Assert
        Assert.Equal(talkIds[1], Assert.Single(conference.Talks).Id);
        var withdrawn = Assert.IsType<TalkSubmissionWithdrawnEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(conference.Id.Value.Value, withdrawn.AggregateId);
        Assert.Equal(talkIds[0].Value.Value, withdrawn.TalkId);
        Assert.Equal(requestId.Value.Value, withdrawn.RequestId);
    }

    [Fact]
    public void WithdrawTalk_ARejectedTalk_RemovesIt()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, accept: false);
        conference.RejectTalk(talkIds[0]);

        // Act
        conference.WithdrawTalk(talkIds[0], new WithdrawalRequestId(GuidV7.NewGuid()));

        // Assert
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void WithdrawTalk_ARejectedScheduledTalk_FreesItsRoom()
    {
        // Arrange - a talk keeps its room when it is rejected after it was scheduled
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.RejectTalk(talkIds[0]);

        // Act
        conference.WithdrawTalk(talkIds[0], new WithdrawalRequestId(GuidV7.NewGuid()));

        // Assert
        conference.RemoveRoom(roomIds[0]);
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void WithdrawTalk_AnAcceptedTalk_KeepsItAndRaisesTalkWithdrawalRefusedEvent()
    {
        // Arrange - accepted, the program not yet published
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        conference.ClearUncommittedEvents();
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());

        // Act
        conference.WithdrawTalk(talkIds[0], requestId);

        // Assert
        Assert.Equal(TalkStatus.Accepted, Assert.Single(conference.Talks).Status);
        var refused = Assert.IsType<TalkWithdrawalRefusedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(conference.Id.Value.Value, refused.AggregateId);
        Assert.Equal(talkIds[0].Value.Value, refused.TalkId);
        Assert.Equal(requestId.Value.Value, refused.RequestId);
    }

    [Fact]
    public void WithdrawTalk_ATalkInThePublishedProgram_IsRefused()
    {
        // Arrange
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();

        // Act
        conference.WithdrawTalk(talkIds[0], new WithdrawalRequestId(GuidV7.NewGuid()));

        // Assert
        Assert.IsType<TalkWithdrawalRefusedEvent>(Assert.Single(conference.GetUncommittedEvents()));
        Assert.Equal(3, conference.Talks.Count);
    }

    [Fact]
    public void WithdrawTalk_ARejectedTalkWhenProgramIsPublished_RemovesIt()
    {
        // Arrange - the published program does not show a rejected talk
        var (conference, talkIds) = CreateConferenceWithPublishedProgram();

        // Act
        conference.WithdrawTalk(talkIds[2], new WithdrawalRequestId(GuidV7.NewGuid()));

        // Assert
        Assert.Equal(2, conference.Talks.Count);
        Assert.IsType<TalkSubmissionWithdrawnEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void WithdrawTalk_ATalkThatIsNotRegistered_StillAnswers()
    {
        // Arrange - a submission the conference turned away never became a talk of the conference
        var (conference, _, _) = CreateConferenceWithTalks(1, accept: false);
        conference.ClearUncommittedEvents();

        // Act
        conference.WithdrawTalk(
            new TalkId(GuidV7.NewGuid()),
            new WithdrawalRequestId(GuidV7.NewGuid())
        );

        // Assert
        Assert.Single(conference.Talks);
        Assert.IsType<TalkSubmissionWithdrawnEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void WithdrawTalk_TheSameRequestTwice_IsAnsweredOnce()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, accept: false);
        var talkTypeId = conference.TalkTypes[0].Id;
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());
        conference.WithdrawTalk(talkIds[0], requestId);
        conference.SubmitTalk(talkIds[0], talkTypeId, Now, new SubmissionVersion(2));
        conference.ClearUncommittedEvents();

        // Act - the old request is delivered again after the talk was submitted once more
        conference.WithdrawTalk(talkIds[0], requestId);

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Single(conference.Talks);
    }

    [Fact]
    public void WithdrawTalk_ARefusedRequestDeliveredAgain_StaysRefused()
    {
        // Arrange - refused while accepted, the organizer changed their mind afterwards
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());
        conference.WithdrawTalk(talkIds[0], requestId);
        conference.RejectTalk(talkIds[0]);
        conference.ClearUncommittedEvents();

        // Act
        conference.WithdrawTalk(talkIds[0], requestId);

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Single(conference.Talks);
    }

    [Fact]
    public void WithdrawTalk_ANewRequestAfterARefusal_IsDecidedAgain()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1);
        conference.WithdrawTalk(talkIds[0], new WithdrawalRequestId(GuidV7.NewGuid()));
        conference.RejectTalk(talkIds[0]);

        // Act
        conference.WithdrawTalk(talkIds[0], new WithdrawalRequestId(GuidV7.NewGuid()));

        // Assert
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void LoadFromHistory_WithdrawalStoredWithoutRequestId_RemovesTheTalk()
    {
        // Arrange - as stored before withdrawals were requested
        var (source, talkIds, _) = CreateConferenceWithTalks(1, accept: false);
        var stored = JsonSerializer.Deserialize<TalkSubmissionWithdrawnEvent>(
            $$"""
            {"AggregateId":"{{source.Id.Value.Value}}","OccurredAt":"2026-05-01T00:00:00+00:00","TalkId":"{{talkIds[
                0
            ].Value.Value}}"}
            """
        )!;

        // Act
        var conference = ConferenceAggregate.LoadFromHistory([
            .. source.GetUncommittedEvents(),
            stored,
        ]);

        // Assert
        Assert.Null(stored.RequestId);
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_NamesTheSubmissionItAnswers()
    {
        // Arrange
        var (conference, talkTypeId) = CreateConferenceAcceptingSubmissions();
        var talkId = new TalkId(GuidV7.NewGuid());

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));

        // Assert
        var registered = Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(7, registered.SubmissionVersion);
        Assert.Equal(new SubmissionVersion(7), Assert.Single(conference.Talks).Submission);
        Assert.True(conference.HoldsSubmission(talkId, new SubmissionVersion(7)));
        Assert.False(conference.HoldsSubmission(talkId, new SubmissionVersion(8)));
        Assert.False(
            conference.HoldsSubmission(new TalkId(GuidV7.NewGuid()), new SubmissionVersion(7))
        );
    }

    [Fact]
    public void SubmitTalk_RefusedSubmission_NamesTheSubmissionItAnswers()
    {
        // Arrange
        var (conference, _) = CreateConferenceAcceptingSubmissions();

        // Act
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            new TalkTypeId(GuidV7.NewGuid()),
            Now,
            new SubmissionVersion(7)
        );

        // Assert
        var rejected = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(7, rejected.SubmissionVersion);
    }

    [Fact]
    public void SubmitTalk_RegisteredSubmissionHeardOfAgain_ChangesNothing()
    {
        // Arrange
        var (conference, talkTypeId) = CreateConferenceAcceptingSubmissions();
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Single(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_RefusedSubmissionHeardOfAgain_StaysRefused()
    {
        // Arrange - refused while still in Draft, then the call opens
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_NewSubmissionAfterARefusedOne_IsDecidedAfresh()
    {
        // Arrange
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(9));

        // Assert
        Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void SubmitTalk_WithdrawnSubmissionHeardOfAgain_DoesNotTakeTheTalkBack()
    {
        // Arrange
        var (conference, talkTypeId) = CreateConferenceAcceptingSubmissions();
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));
        conference.WithdrawTalk(talkId, new WithdrawalRequestId(GuidV7.NewGuid()));
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Empty(conference.Talks);
        Assert.False(conference.HoldsSubmission(talkId, new SubmissionVersion(7)));
    }

    [Fact]
    public void SubmitTalk_TalkRegisteredWithoutASubmissionVersion_IsTakenAsItsRepeat()
    {
        // Arrange - stored before submissions were told apart
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        var oldTalkId = new TalkId(GuidV7.NewGuid());
        var created = CreatedEvent(ConferenceStatus.CallForSpeakers);
        var conference = ConferenceAggregate.LoadFromHistory([
            created,
            new TalkTypeDefinedEvent(created.AggregateId, Now, talkTypeId.Value, "Talk", 45),
            new TalkSubmissionRegisteredEvent(
                created.AggregateId,
                Now,
                oldTalkId.Value,
                talkTypeId.Value
            ),
        ]);

        // Act
        conference.SubmitTalk(oldTalkId, talkTypeId, Now, new SubmissionVersion(7));

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.True(conference.HoldsSubmission(oldTalkId, new SubmissionVersion(7)));
    }

    [Fact]
    public void SubmitTalk_AnotherTalkWithoutASubmissionVersion_DoesNotStandInTheWay()
    {
        // Arrange - stored before submissions were told apart
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        var oldTalkId = new TalkId(GuidV7.NewGuid());
        var created = CreatedEvent(ConferenceStatus.CallForSpeakers);
        var conference = ConferenceAggregate.LoadFromHistory([
            created,
            new TalkTypeDefinedEvent(created.AggregateId, Now, talkTypeId.Value, "Talk", 45),
            new TalkSubmissionRegisteredEvent(
                created.AggregateId,
                Now,
                oldTalkId.Value,
                talkTypeId.Value
            ),
        ]);

        // Act
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            talkTypeId,
            Now,
            new SubmissionVersion(7)
        );

        // Assert
        Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void LoadFromHistory_RefusalWithASubmissionVersion_IsRememberedAsAnswered()
    {
        // Arrange
        var (source, talkTypeId) = CreateConferenceAcceptingSubmissions();
        var talkId = new TalkId(GuidV7.NewGuid());
        var conference = ConferenceAggregate.LoadFromHistory([
            CreatedEvent(ConferenceStatus.CallForSpeakers),
            new TalkSubmissionRejectedEvent(
                source.Id.Value,
                Now,
                talkId.Value,
                "Refused.",
                "NotAcceptingSubmissions",
                7
            ),
        ]);

        // Act
        conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(7));

        // Assert
        Assert.Empty(conference.GetUncommittedEvents());
    }

    private static (ConferenceAggregate, TalkTypeId) CreateConferenceAcceptingSubmissions()
    {
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ClearUncommittedEvents();
        return (conference, talkTypeId);
    }

    [Fact]
    public void SubmitTalk_AfterWithdrawal_RegistersTheTalkAgain()
    {
        // Arrange
        var (conference, talkIds, _) = CreateConferenceWithTalks(1, accept: false);
        var talkTypeId = conference.TalkTypes[0].Id;
        conference.WithdrawTalk(talkIds[0], new WithdrawalRequestId(GuidV7.NewGuid()));
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(talkIds[0], talkTypeId, Now, new SubmissionVersion(2));

        // Assert
        Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(TalkStatus.Submitted, Assert.Single(conference.Talks).Status);
    }

    [Fact]
    public void RemoveRoom_UsedByAScheduledTalk_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => conference.RemoveRoom(roomIds[0]));
        Assert.Contains("Room 1", exception.Message);
        Assert.Contains("used by scheduled talks", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(2, conference.Rooms.Count);
    }

    [Fact]
    public void RemoveRoom_UsedByARejectedTalk_ThrowsDomainException()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.RejectTalk(talkIds[0]);

        // Act & Assert
        Assert.Throws<DomainException>(() => conference.RemoveRoom(roomIds[0]));
    }

    [Fact]
    public void RemoveRoom_OtherRoomThanTheOneAScheduledTalkUses_RemovesIt()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(2);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[1], NineToTen());

        // Act
        conference.RemoveRoom(roomIds[1]);

        // Assert
        Assert.Equal(roomIds[0], Assert.Single(conference.Rooms).Id);
    }

    [Fact]
    public void RemoveRoom_AfterTheTalkWasTakenOutOfTheSchedule_RemovesIt()
    {
        // Arrange
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(1);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.UnscheduleTalk(talkIds[0]);

        // Act
        conference.RemoveRoom(roomIds[0]);

        // Assert
        Assert.Equal(roomIds[1], Assert.Single(conference.Rooms).Id);
    }

    [Fact]
    public void RemoveRoom_WhenProgramIsPublishedAndNoTalkUsesTheRoom_RemovesIt()
    {
        // Arrange
        var (conference, _) = CreateConferenceWithPublishedProgram();
        var unusedRoom = new RoomId(GuidV7.NewGuid());
        // A room added after publication is unused, so nothing in the program depends on it.
        conference.AddRoom(unusedRoom, new Text("Room 3"));

        // Act
        conference.RemoveRoom(unusedRoom);

        // Assert
        Assert.DoesNotContain(conference.Rooms, r => r.Id == unusedRoom);
    }

    /// <summary>
    /// A conference whose program is published: two accepted talks, both scheduled into one of the
    /// two rooms at 09:00 on the first day, and a third talk that was rejected.
    /// </summary>
    private static (
        ConferenceAggregate Conference,
        TalkId[] TalkIds
    ) CreateConferenceWithPublishedProgram()
    {
        var (conference, talkIds, roomIds) = CreateConferenceWithTalks(3);
        conference.ScheduleTalk(talkIds[0], NineToTen(), roomIds[0]);
        conference.ScheduleTalk(talkIds[1], NineToTen(), roomIds[1]);
        conference.RejectTalk(talkIds[2]);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);
        conference.ClearUncommittedEvents();
        return (conference, talkIds);
    }

    /// <summary>
    /// A conference on 18 and 19 May 2027 in call-for-speakers status, with the given number of
    /// submitted (and by default accepted) talks of one talk type, and two rooms.
    /// </summary>
    private static (
        ConferenceAggregate Conference,
        TalkId[] TalkIds,
        RoomId[] RoomIds
    ) CreateConferenceWithTalks(int talks, bool accept = true, int talkTypeMinutes = 45)
    {
        var conference = CreateValidConference();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), talkTypeMinutes);
        var roomIds = new[] { new RoomId(GuidV7.NewGuid()), new RoomId(GuidV7.NewGuid()) };
        conference.AddRoom(roomIds[0], new Text("Room 1"));
        conference.AddRoom(roomIds[1], new Text("Room 2"));
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        var talkIds = Enumerable
            .Range(0, talks)
            .Select(_ => new TalkId(GuidV7.NewGuid()))
            .ToArray();
        foreach (var talkId in talkIds)
        {
            conference.SubmitTalk(talkId, talkTypeId, Now, new SubmissionVersion(1));
            if (accept)
            {
                conference.AcceptTalk(talkId);
            }
        }

        return (conference, talkIds, roomIds);
    }

    private static DateTimeOffset At(int dayOfMay, int hour, int minute = 0) =>
        new(2027, 5, dayOfMay, hour, minute, 0, TimeSpan.Zero);

    private static Time NineToTen() =>
        new(
            new DateTimeOffset(2027, 5, 18, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 5, 18, 10, 0, 0, TimeSpan.Zero)
        );

    private static ConferenceAggregate CreateValidConference()
    {
        var id = new ConferenceId(GuidV7.NewGuid());
        var name = new Text("Test Conference");
        var time = new Time(
            new DateTimeOffset(2027, 5, 18, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 5, 19, 0, 0, 0, TimeSpan.Zero)
        );
        var location = new Location(
            new Text("Test Venue"),
            new Address("123 Main St", "Springfield", "IL", "62701", "US")
        );
        var organizerId = new OrganizerId(GuidV7.NewGuid());

        return ConferenceAggregate.Create(id, name, time, location, organizerId, Today);
    }
}
