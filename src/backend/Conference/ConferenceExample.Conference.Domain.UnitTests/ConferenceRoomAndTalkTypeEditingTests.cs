using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Domain.UnitTests;

/// <summary>
/// Rooms get a capacity and can be renamed; talk types can be renamed and given another duration.
/// A room that talks are scheduled in keeps its name, a published program locks the rooms, and a
/// talk type keeps fitting the slots of the talks that already sit in them.
/// </summary>
public class ConferenceRoomAndTalkTypeEditingTests
{
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NineOClock = new(2027, 5, 18, 9, 0, 0, TimeSpan.Zero);

    // --- Rooms: capacity when adding --------------------------------------------------------

    [Fact]
    public void AddRoom_WithCapacity_KeepsTheCapacity()
    {
        var conference = CreateConference();
        var roomId = new RoomId(GuidV7.NewGuid());

        conference.AddRoom(roomId, new Text("Main Hall"), 250);

        Assert.Equal(250, Assert.Single(conference.Rooms).Capacity);
        var added = Assert.IsType<RoomAddedEvent>(
            Assert.Single(conference.GetUncommittedEvents(), e => e is RoomAddedEvent)
        );
        Assert.Equal(250, added.Capacity);
    }

    [Fact]
    public void AddRoom_WithoutCapacity_LeavesItEmpty()
    {
        var conference = CreateConference();

        conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"));

        Assert.Null(Assert.Single(conference.Rooms).Capacity);
    }

    [Theory]
    [InlineData(Room.MinCapacity)]
    [InlineData(Room.MaxCapacity)]
    public void AddRoom_WithCapacityAtTheLimits_Succeeds(int capacity)
    {
        var conference = CreateConference();

        conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"), capacity);

        Assert.Equal(capacity, Assert.Single(conference.Rooms).Capacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(Room.MaxCapacity + 1)]
    public void AddRoom_WithImplausibleCapacity_ThrowsArgumentException(int capacity)
    {
        var conference = CreateConference();

        var exception = Assert.Throws<ArgumentException>(() =>
            conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"), capacity)
        );

        Assert.Equal("capacity", exception.ParamName);
        Assert.Contains("between 1 and 10000", exception.Message);
        Assert.Empty(conference.Rooms);
    }

    [Fact]
    public void LoadFromHistory_RoomAddedBeforeCapacitiesExisted_HasNoCapacity()
    {
        var created = CreatedEvent(ConferenceStatus.Draft);
        var added = new RoomAddedEvent(
            created.AggregateId,
            DateTimeOffset.UtcNow,
            GuidV7.NewGuid(),
            "Main Hall"
        );

        var conference = ConferenceAggregate.LoadFromHistory([created, added]);

        var room = Assert.Single(conference.Rooms);
        Assert.Equal("Main Hall", room.Name.Value);
        Assert.Null(room.Capacity);
    }

    // --- Rooms: updating --------------------------------------------------------------------

    [Fact]
    public void UpdateRoom_ChangesNameAndCapacity()
    {
        var (conference, roomIds) = CreateConferenceWithRooms();
        conference.ClearUncommittedEvents();

        conference.UpdateRoom(roomIds[0], new Text("Elbe"), 120);

        var room = conference.Rooms.Single(r => r.Id == roomIds[0]);
        Assert.Equal("Elbe", room.Name.Value);
        Assert.Equal(120, room.Capacity);
        var updated = Assert.IsType<RoomUpdatedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal((Guid)roomIds[0].Value, updated.RoomId);
        Assert.Equal("Elbe", updated.RoomName);
        Assert.Equal(120, updated.Capacity);
        Assert.Equal((Guid)conference.Id.Value, updated.AggregateId);
    }

    [Fact]
    public void UpdateRoom_LeavesTheOtherRoomsAlone()
    {
        var (conference, roomIds) = CreateConferenceWithRooms();

        conference.UpdateRoom(roomIds[0], new Text("Elbe"), 120);

        var other = conference.Rooms.Single(r => r.Id == roomIds[1]);
        Assert.Equal("Room 2", other.Name.Value);
        Assert.Equal(40, other.Capacity);
    }

    [Fact]
    public void UpdateRoom_WithoutCapacity_RemovesIt()
    {
        var (conference, roomIds) = CreateConferenceWithRooms();

        conference.UpdateRoom(roomIds[1], new Text("Room 2"), null);

        Assert.Null(conference.Rooms.Single(r => r.Id == roomIds[1]).Capacity);
    }

    [Fact]
    public void UpdateRoom_ReplaysFromHistory()
    {
        var (conference, roomIds) = CreateConferenceWithRooms();
        conference.UpdateRoom(roomIds[0], new Text("Elbe"), 120);

        var replayed = ConferenceAggregate.LoadFromHistory(conference.GetUncommittedEvents());

        var room = replayed.Rooms.Single(r => r.Id == roomIds[0]);
        Assert.Equal("Elbe", room.Name.Value);
        Assert.Equal(120, room.Capacity);
        Assert.Equal(2, replayed.Rooms.Count);
    }

    [Theory]
    [InlineData(Room.MinCapacity)]
    [InlineData(Room.MaxCapacity)]
    public void UpdateRoom_WithCapacityAtTheLimits_Succeeds(int capacity)
    {
        var (conference, roomIds) = CreateConferenceWithRooms();

        conference.UpdateRoom(roomIds[0], new Text("Room 1"), capacity);

        Assert.Equal(capacity, conference.Rooms.Single(r => r.Id == roomIds[0]).Capacity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(Room.MaxCapacity + 1)]
    public void UpdateRoom_WithImplausibleCapacity_ThrowsArgumentException(int capacity)
    {
        var (conference, roomIds) = CreateConferenceWithRooms();
        conference.ClearUncommittedEvents();

        var exception = Assert.Throws<ArgumentException>(() =>
            conference.UpdateRoom(roomIds[0], new Text("Room 1"), capacity)
        );

        Assert.Equal("capacity", exception.ParamName);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void UpdateRoom_UnknownRoom_ThrowsNotPartOfConferenceException()
    {
        var (conference, _) = CreateConferenceWithRooms();

        var exception = Assert.Throws<NotPartOfConferenceException>(() =>
            conference.UpdateRoom(new RoomId(GuidV7.NewGuid()), new Text("Elbe"), null)
        );

        Assert.Contains("does not exist", exception.Message);
    }

    [Theory]
    [InlineData("Room 2")]
    [InlineData("ROOM 2")]
    public void UpdateRoom_NameOfAnotherRoom_ThrowsDomainException(string name)
    {
        var (conference, roomIds) = CreateConferenceWithRooms();
        conference.ClearUncommittedEvents();

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateRoom(roomIds[0], new Text(name), null)
        );

        Assert.Contains("already exists", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal("Room 1", conference.Rooms.Single(r => r.Id == roomIds[0]).Name.Value);
    }

    [Fact]
    public void UpdateRoom_ChangingOnlyTheCaseOfItsOwnName_Succeeds()
    {
        var (conference, roomIds) = CreateConferenceWithRooms();

        conference.UpdateRoom(roomIds[0], new Text("ROOM 1"), 10);

        Assert.Equal("ROOM 1", conference.Rooms.Single(r => r.Id == roomIds[0]).Name.Value);
    }

    [Fact]
    public void UpdateRoom_KeepingItsNameWhileAnotherRoomHasTheSameNameInOtherCase_Succeeds()
    {
        // Only a rename is checked against the other rooms; an unchanged name stays as it is.
        var created = CreatedEvent(ConferenceStatus.Draft);
        var first = new RoomAddedEvent(created.AggregateId, Today, GuidV7.NewGuid(), "Elbe");
        var second = new RoomAddedEvent(created.AggregateId, Today, GuidV7.NewGuid(), "ELBE");
        var conference = ConferenceAggregate.LoadFromHistory([created, first, second]);

        conference.UpdateRoom(new RoomId(new GuidV7(second.RoomId)), new Text("ELBE"), 30);

        Assert.Equal(
            30,
            conference.Rooms.Single(r => r.Id.Value == (GuidV7)second.RoomId).Capacity
        );
    }

    [Fact]
    public void UpdateRoom_RenamingARoomWithScheduledTalks_ThrowsDomainException()
    {
        var (conference, roomIds, talkIds) = CreateConferenceWithAScheduledTalk();
        conference.ClearUncommittedEvents();

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateRoom(roomIds[0], new Text("Elbe"), 120)
        );

        Assert.Contains("Room 1", exception.Message);
        Assert.Contains("cannot be renamed", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal("Room 1", conference.Talks.Single(t => t.Id == talkIds[0]).Room?.Name.Value);
    }

    [Fact]
    public void UpdateRoom_ChangingOnlyTheCapacityOfARoomWithScheduledTalks_Succeeds()
    {
        var (conference, roomIds, _) = CreateConferenceWithAScheduledTalk();

        conference.UpdateRoom(roomIds[0], new Text("Room 1"), 120);

        Assert.Equal(120, conference.Rooms.Single(r => r.Id == roomIds[0]).Capacity);
    }

    [Fact]
    public void UpdateRoom_RenamingAnotherRoomThanTheOneAScheduledTalkUses_Succeeds()
    {
        var (conference, roomIds, _) = CreateConferenceWithAScheduledTalk();

        conference.UpdateRoom(roomIds[1], new Text("Elbe"), null);

        Assert.Equal("Elbe", conference.Rooms.Single(r => r.Id == roomIds[1]).Name.Value);
    }

    [Fact]
    public void UpdateRoom_RenamingAfterTheTalkWasTakenOutOfTheSchedule_Succeeds()
    {
        var (conference, roomIds, talkIds) = CreateConferenceWithAScheduledTalk();
        conference.UnscheduleTalk(talkIds[0]);

        conference.UpdateRoom(roomIds[0], new Text("Elbe"), null);

        Assert.Equal("Elbe", conference.Rooms.Single(r => r.Id == roomIds[0]).Name.Value);
    }

    [Theory]
    [InlineData(ConferenceStatus.Draft)]
    [InlineData(ConferenceStatus.CallForSpeakers)]
    [InlineData(ConferenceStatus.CallForSpeakersClosed)]
    public void UpdateRoom_UntilTheProgramIsPublished_Succeeds(ConferenceStatus status)
    {
        var (conference, roomId) = CreateConferenceInStatusWithARoom(status);

        conference.UpdateRoom(roomId, new Text("Elbe"), 80);

        Assert.Equal("Elbe", Assert.Single(conference.Rooms).Name.Value);
    }

    [Fact]
    public void UpdateRoom_AfterThePublication_ThrowsDomainException()
    {
        var (conference, roomId) = CreateConferenceInStatusWithARoom(
            ConferenceStatus.ProgramPublished
        );

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateRoom(roomId, new Text("Room 1"), 80)
        );

        Assert.Contains("published", exception.Message);
        Assert.Contains("Rooms can no longer be edited", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void LoadFromHistory_RoomUpdatedForUnknownRoom_ThrowsInvalidOperationException()
    {
        var created = CreatedEvent(ConferenceStatus.Draft);
        var updated = new RoomUpdatedEvent(
            created.AggregateId,
            Today,
            GuidV7.NewGuid(),
            "Elbe",
            null
        );

        Assert.Throws<InvalidOperationException>(() =>
            ConferenceAggregate.LoadFromHistory([created, updated])
        );
    }

    // --- Talk types: updating ---------------------------------------------------------------

    [Fact]
    public void UpdateTalkType_ChangesNameAndDuration()
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();
        conference.ClearUncommittedEvents();

        conference.UpdateTalkType(talkTypeIds[0], new Text("Lecture"), 50);

        var talkType = conference.TalkTypes.Single(tt => tt.Id == talkTypeIds[0]);
        Assert.Equal("Lecture", talkType.Name.Value);
        Assert.Equal(50, talkType.DurationInMinutes);
        var updated = Assert.IsType<TalkTypeUpdatedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal((Guid)talkTypeIds[0].Value, updated.TalkTypeId);
        Assert.Equal("Lecture", updated.TalkTypeName);
        Assert.Equal(50, updated.TalkTypeDurationInMinutes);
        Assert.Equal((Guid)conference.Id.Value, updated.AggregateId);
    }

    [Fact]
    public void UpdateTalkType_LeavesTheOtherTalkTypesAndTheOrderAlone()
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();

        conference.UpdateTalkType(talkTypeIds[0], new Text("Lecture"), 50);

        Assert.Equal(
            ["Lecture", "Workshop"],
            conference.TalkTypes.Select(tt => tt.Name.Value).ToArray()
        );
        Assert.Equal(90, conference.TalkTypes[1].DurationInMinutes);
    }

    [Fact]
    public void UpdateTalkType_ReplaysFromHistory()
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();
        conference.UpdateTalkType(talkTypeIds[1], new Text("Hands-on"), 120);

        var replayed = ConferenceAggregate.LoadFromHistory(conference.GetUncommittedEvents());

        Assert.Equal(
            ["Talk", "Hands-on"],
            replayed.TalkTypes.Select(tt => tt.Name.Value).ToArray()
        );
        Assert.Equal(120, replayed.TalkTypes[1].DurationInMinutes);
        Assert.Equal(talkTypeIds[1], replayed.TalkTypes[1].Id);
    }

    [Theory]
    [InlineData(TalkType.MinDurationInMinutes)]
    [InlineData(TalkType.MaxDurationInMinutes)]
    public void UpdateTalkType_WithDurationAtTheLimits_Succeeds(int minutes)
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();

        conference.UpdateTalkType(talkTypeIds[0], new Text("Talk"), minutes);

        Assert.Equal(minutes, conference.TalkTypes[0].DurationInMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(TalkType.MaxDurationInMinutes + 1)]
    public void UpdateTalkType_WithImplausibleDuration_ThrowsArgumentException(int minutes)
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();
        conference.ClearUncommittedEvents();

        var exception = Assert.Throws<ArgumentException>(() =>
            conference.UpdateTalkType(talkTypeIds[0], new Text("Talk"), minutes)
        );

        Assert.Equal("durationInMinutes", exception.ParamName);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void UpdateTalkType_UnknownTalkType_ThrowsNotPartOfConferenceException()
    {
        var (conference, _) = CreateDraftWithTalkTypes();

        var exception = Assert.Throws<NotPartOfConferenceException>(() =>
            conference.UpdateTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Lecture"), 50)
        );

        Assert.Contains("does not exist", exception.Message);
    }

    [Theory]
    [InlineData(ConferenceStatus.CallForSpeakers)]
    [InlineData(ConferenceStatus.CallForSpeakersClosed)]
    [InlineData(ConferenceStatus.ProgramPublished)]
    public void UpdateTalkType_AfterTheDraft_ThrowsDomainException(ConferenceStatus status)
    {
        var created = CreatedEvent(status);
        var talkTypeId = GuidV7.NewGuid();
        var defined = new TalkTypeDefinedEvent(created.AggregateId, Today, talkTypeId, "Talk", 45);
        var conference = ConferenceAggregate.LoadFromHistory([created, defined]);

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateTalkType(new TalkTypeId(talkTypeId), new Text("Lecture"), 50)
        );

        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains(status.ToString(), exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal("Talk", Assert.Single(conference.TalkTypes).Name.Value);
    }

    [Theory]
    [InlineData("Workshop")]
    [InlineData("WORKSHOP")]
    public void UpdateTalkType_NameOfAnotherTalkType_ThrowsDomainException(string name)
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();
        conference.ClearUncommittedEvents();

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateTalkType(talkTypeIds[0], new Text(name), 45)
        );

        Assert.Contains("already exists", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Theory]
    [InlineData("Talk")]
    [InlineData("TALK")]
    public void UpdateTalkType_KeepingItsOwnNameInAnyCase_Succeeds(string name)
    {
        var (conference, talkTypeIds) = CreateDraftWithTalkTypes();

        conference.UpdateTalkType(talkTypeIds[0], new Text(name), 60);

        Assert.Equal(name, conference.TalkTypes[0].Name.Value);
        Assert.Equal(60, conference.TalkTypes[0].DurationInMinutes);
    }

    [Fact]
    public void UpdateTalkType_LongerThanASlotOfATalkOfThisType_ThrowsDomainException()
    {
        var (conference, talkTypeId, _) = CreateDraftWithAScheduledTalk(slotMinutes: 60);

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateTalkType(talkTypeId, new Text("Talk"), 61)
        );

        Assert.Contains("'Talk'", exception.Message);
        Assert.Contains("61 minutes", exception.Message);
        Assert.Contains("shorter slots", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(45, conference.TalkTypes.Single(tt => tt.Id == talkTypeId).DurationInMinutes);
    }

    [Theory]
    [InlineData(60)]
    [InlineData(10)]
    public void UpdateTalkType_AsLongAsOrShorterThanTheSlots_Succeeds(int minutes)
    {
        var (conference, talkTypeId, _) = CreateDraftWithAScheduledTalk(slotMinutes: 60);

        conference.UpdateTalkType(talkTypeId, new Text("Talk"), minutes);

        Assert.Equal(
            minutes,
            conference.TalkTypes.Single(tt => tt.Id == talkTypeId).DurationInMinutes
        );
    }

    [Fact]
    public void UpdateTalkType_LongerThanASlotOfATalkOfAnotherType_Succeeds()
    {
        var (conference, _, otherTalkTypeId) = CreateDraftWithAScheduledTalk(slotMinutes: 60);

        conference.UpdateTalkType(otherTalkTypeId, new Text("Workshop"), 180);

        Assert.Equal(
            180,
            conference.TalkTypes.Single(tt => tt.Id == otherTalkTypeId).DurationInMinutes
        );
    }

    [Fact]
    public void UpdateTalkType_LongerWhileNoTalkOfThisTypeIsScheduled_Succeeds()
    {
        var created = CreatedEvent(ConferenceStatus.Draft);
        var talkTypeId = GuidV7.NewGuid();
        var defined = new TalkTypeDefinedEvent(created.AggregateId, Today, talkTypeId, "Talk", 45);
        var submitted = new TalkSubmissionRegisteredEvent(
            created.AggregateId,
            Today,
            GuidV7.NewGuid(),
            talkTypeId
        );
        var conference = ConferenceAggregate.LoadFromHistory([created, defined, submitted]);

        conference.UpdateTalkType(new TalkTypeId(talkTypeId), new Text("Talk"), 300);

        Assert.Equal(300, Assert.Single(conference.TalkTypes).DurationInMinutes);
    }

    [Fact]
    public void LoadFromHistory_TalkTypeUpdatedForUnknownTalkType_ThrowsInvalidOperationException()
    {
        var created = CreatedEvent(ConferenceStatus.Draft);
        var updated = new TalkTypeUpdatedEvent(
            created.AggregateId,
            Today,
            GuidV7.NewGuid(),
            "Talk",
            45
        );

        Assert.Throws<InvalidOperationException>(() =>
            ConferenceAggregate.LoadFromHistory([created, updated])
        );
    }

    // --- Talk types: removing ---------------------------------------------------------------

    [Fact]
    public void RemoveTalkType_UsedBySubmittedTalks_ThrowsDomainException()
    {
        // A draft cannot register submissions, so a draft that holds one can only be rebuilt from
        // its history; the talk type must still not disappear from under the submission.
        var (conference, talkTypeId, _) = CreateDraftWithAScheduledTalk(slotMinutes: 60);

        var exception = Assert.Throws<DomainException>(() => conference.RemoveTalkType(talkTypeId));

        Assert.Contains("'Talk'", exception.Message);
        Assert.Contains("used by submitted talks", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(2, conference.TalkTypes.Count);
    }

    [Fact]
    public void RemoveTalkType_NotUsedByAnySubmission_RemovesItWhileATalkOfAnotherTypeExists()
    {
        var (conference, _, otherTalkTypeId) = CreateDraftWithAScheduledTalk(slotMinutes: 60);

        conference.RemoveTalkType(otherTalkTypeId);

        Assert.DoesNotContain(conference.TalkTypes, tt => tt.Id == otherTalkTypeId);
        Assert.Single(conference.TalkTypes);
    }

    // --- Fixtures ---------------------------------------------------------------------------

    private static ConferenceCreatedEvent CreatedEvent(ConferenceStatus status) =>
        new(
            GuidV7.NewGuid(),
            Today,
            "Test Conference",
            new DateTimeOffset(2027, 5, 18, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2027, 5, 19, 0, 0, 0, TimeSpan.Zero),
            "Test Venue",
            "123 Main St",
            "Springfield",
            "IL",
            "62701",
            "US",
            GuidV7.NewGuid(),
            status.ToString()
        );

    private static ConferenceAggregate CreateConference() =>
        ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("Test Conference"),
            new Time(
                new DateTimeOffset(2027, 5, 18, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2027, 5, 19, 0, 0, 0, TimeSpan.Zero)
            ),
            new Location(
                new Text("Test Venue"),
                new Address("123 Main St", "Springfield", "IL", "62701", "US")
            ),
            new OrganizerId(GuidV7.NewGuid()),
            Today
        );

    /// <summary>A draft with the rooms "Room 1" (no capacity) and "Room 2" (40 people).</summary>
    private static (ConferenceAggregate Conference, RoomId[] RoomIds) CreateConferenceWithRooms()
    {
        var conference = CreateConference();
        var roomIds = new[] { new RoomId(GuidV7.NewGuid()), new RoomId(GuidV7.NewGuid()) };
        conference.AddRoom(roomIds[0], new Text("Room 1"));
        conference.AddRoom(roomIds[1], new Text("Room 2"), 40);
        return (conference, roomIds);
    }

    /// <summary>The conference in the call for speakers with one accepted talk in "Room 1".</summary>
    private static (
        ConferenceAggregate Conference,
        RoomId[] RoomIds,
        TalkId[] TalkIds
    ) CreateConferenceWithAScheduledTalk()
    {
        var (conference, roomIds) = CreateConferenceWithRooms();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Today, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, new Time(NineOClock, NineOClock.AddHours(1)), roomIds[0]);
        return (conference, roomIds, [talkId]);
    }

    private static (
        ConferenceAggregate Conference,
        RoomId RoomId
    ) CreateConferenceInStatusWithARoom(ConferenceStatus status)
    {
        var created = CreatedEvent(status);
        var roomId = GuidV7.NewGuid();
        var added = new RoomAddedEvent(created.AggregateId, Today, roomId, "Room 1");
        return (ConferenceAggregate.LoadFromHistory([created, added]), new RoomId(roomId));
    }

    /// <summary>A draft with the talk types "Talk" (45 minutes) and "Workshop" (90 minutes).</summary>
    private static (
        ConferenceAggregate Conference,
        TalkTypeId[] TalkTypeIds
    ) CreateDraftWithTalkTypes()
    {
        var conference = CreateConference();
        var talkTypeIds = new[]
        {
            new TalkTypeId(GuidV7.NewGuid()),
            new TalkTypeId(GuidV7.NewGuid()),
        };
        conference.DefineTalkType(talkTypeIds[0], new Text("Talk"), 45);
        conference.DefineTalkType(talkTypeIds[1], new Text("Workshop"), 90);
        return (conference, talkTypeIds);
    }

    /// <summary>
    /// A draft rebuilt from history with the talk types "Talk" and "Workshop" and one talk of the
    /// type "Talk" in a slot of the given length. A draft never holds submissions through its own
    /// methods, so the history is written out.
    /// </summary>
    private static (
        ConferenceAggregate Conference,
        TalkTypeId TalkTypeId,
        TalkTypeId OtherTalkTypeId
    ) CreateDraftWithAScheduledTalk(int slotMinutes)
    {
        var created = CreatedEvent(ConferenceStatus.Draft);
        var talkTypeId = GuidV7.NewGuid();
        var otherTalkTypeId = GuidV7.NewGuid();
        var talkId = GuidV7.NewGuid();
        var conference = ConferenceAggregate.LoadFromHistory([
            created,
            new TalkTypeDefinedEvent(created.AggregateId, Today, talkTypeId, "Talk", 45),
            new TalkTypeDefinedEvent(created.AggregateId, Today, otherTalkTypeId, "Workshop", 90),
            new TalkSubmissionRegisteredEvent(created.AggregateId, Today, talkId, talkTypeId),
            new TalkScheduledEvent(
                created.AggregateId,
                Today,
                talkId,
                NineOClock,
                NineOClock.AddMinutes(slotMinutes)
            ),
        ]);
        return (conference, new TalkTypeId(talkTypeId), new TalkTypeId(otherTalkTypeId));
    }
}
