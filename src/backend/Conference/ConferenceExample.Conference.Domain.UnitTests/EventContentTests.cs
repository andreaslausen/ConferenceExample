using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.TimeSlotManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Domain.UnitTests;

/// <summary>
/// Events are what gets stored, so every field of an event has to carry what the aggregate was told.
/// </summary>
public class EventContentTests
{
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FirstDay = new(2027, 5, 18, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastDay = new(2027, 5, 19, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Deadline = new(2027, 4, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Time Slot = new(FirstDay.AddHours(9), FirstDay.AddHours(10));

    private static readonly Location Venue = new(
        new Text("Test Venue"),
        new Address("123 Main St", "Springfield", "IL", "62701", "US")
    );

    [Fact]
    public void Create_CarriesEveryDetailOfTheConference()
    {
        var id = new ConferenceId(GuidV7.NewGuid());
        var organizerId = new OrganizerId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        var conference = ConferenceAggregate.Create(
            id,
            new Text("Test Conference"),
            new Time(FirstDay, LastDay),
            Venue,
            organizerId,
            Today,
            new Text("Description"),
            new Website("https://example.org"),
            new Text("Speaker notes"),
            Deadline
        );

        var created = SingleEvent<ConferenceCreatedEvent>(conference);
        AssertRaisedBy(conference, created, before);
        Assert.Equal("Test Conference", created.Name);
        Assert.Equal(FirstDay, created.Start);
        Assert.Equal(LastDay, created.End);
        Assert.Equal("Test Venue", created.LocationName);
        Assert.Equal("123 Main St", created.Street);
        Assert.Equal("Springfield", created.City);
        Assert.Equal("IL", created.State);
        Assert.Equal("62701", created.PostalCode);
        Assert.Equal("US", created.Country);
        Assert.Equal<Guid>(organizerId.Value, created.OrganizerId);
        Assert.Equal(nameof(ConferenceStatus.Draft), created.Status);
        Assert.Equal("Description", created.Description);
        Assert.Equal(new Website("https://example.org").Value, created.Website);
        Assert.Equal("Speaker notes", created.SpeakerNotes);
        Assert.Equal(Deadline, created.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_CarriesEveryDetail()
    {
        var conference = CreateDraft();
        var before = DateTimeOffset.UtcNow;

        conference.UpdateDetails(
            new Text("New name"),
            new Time(FirstDay.AddDays(1), LastDay.AddDays(1)),
            new Location(
                new Text("Other Venue"),
                new Address("1 Side St", "Shelbyville", "KY", "40065", "CA")
            ),
            Today,
            new Text("New description"),
            new Website("https://example.com"),
            new Text("New notes"),
            Deadline
        );

        var updated = SingleEvent<ConferenceDetailsUpdatedEvent>(conference);
        AssertRaisedBy(conference, updated, before);
        Assert.Equal("New name", updated.Name);
        Assert.Equal(FirstDay.AddDays(1), updated.Start);
        Assert.Equal(LastDay.AddDays(1), updated.End);
        Assert.Equal("Other Venue", updated.LocationName);
        Assert.Equal("1 Side St", updated.Street);
        Assert.Equal("Shelbyville", updated.City);
        Assert.Equal("KY", updated.State);
        Assert.Equal("40065", updated.PostalCode);
        Assert.Equal("CA", updated.Country);
        Assert.Equal("New description", updated.Description);
        Assert.Equal(new Website("https://example.com").Value, updated.Website);
        Assert.Equal("New notes", updated.SpeakerNotes);
        Assert.Equal(Deadline, updated.SubmissionDeadline);
    }

    [Fact]
    public void ChangeStatus_CarriesTheNewStatus()
    {
        var conference = CreateDraft();
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), 45);
        conference.ClearUncommittedEvents();
        var before = DateTimeOffset.UtcNow;

        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);

        var changed = SingleEvent<ConferenceStatusChangedEvent>(conference);
        AssertRaisedBy(conference, changed, before);
        Assert.Equal(nameof(ConferenceStatus.CallForSpeakers), changed.Status);
    }

    [Fact]
    public void RoomEvents_CarryIdNameAndCapacity()
    {
        var conference = CreateDraft();
        var roomId = new RoomId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        conference.AddRoom(roomId, new Text("Main Hall"), 200);

        var added = SingleEvent<RoomAddedEvent>(conference);
        AssertRaisedBy(conference, added, before);
        Assert.Equal<Guid>(roomId.Value, added.RoomId);
        Assert.Equal("Main Hall", added.RoomName);
        Assert.Equal(200, added.Capacity);

        conference.ClearUncommittedEvents();
        conference.UpdateRoom(roomId, new Text("Small Hall"), 50);

        var updated = SingleEvent<RoomUpdatedEvent>(conference);
        AssertRaisedBy(conference, updated, before);
        Assert.Equal<Guid>(roomId.Value, updated.RoomId);
        Assert.Equal("Small Hall", updated.RoomName);
        Assert.Equal(50, updated.Capacity);
    }

    [Fact]
    public void TalkTypeEvents_CarryIdNameAndDuration()
    {
        var conference = CreateDraft();
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);

        var defined = SingleEvent<TalkTypeDefinedEvent>(conference);
        AssertRaisedBy(conference, defined, before);
        Assert.Equal<Guid>(talkTypeId.Value, defined.TalkTypeId);
        Assert.Equal("Talk", defined.TalkTypeName);
        Assert.Equal(45, defined.TalkTypeDurationInMinutes);

        conference.ClearUncommittedEvents();
        conference.UpdateTalkType(talkTypeId, new Text("Workshop"), 90);

        var updated = SingleEvent<TalkTypeUpdatedEvent>(conference);
        AssertRaisedBy(conference, updated, before);
        Assert.Equal<Guid>(talkTypeId.Value, updated.TalkTypeId);
        Assert.Equal("Workshop", updated.TalkTypeName);
        Assert.Equal(90, updated.TalkTypeDurationInMinutes);
    }

    [Fact]
    public void AddTimeSlot_CarriesIdAndPeriod()
    {
        var conference = CreateDraft();
        var timeSlotId = new TimeSlotId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        conference.AddTimeSlot(timeSlotId, Slot);

        var added = SingleEvent<TimeSlotAddedEvent>(conference);
        AssertRaisedBy(conference, added, before);
        Assert.Equal<Guid>(timeSlotId.Value, added.TimeSlotId);
        Assert.Equal(Slot.Start, added.SlotStart);
        Assert.Equal(Slot.End, added.SlotEnd);
    }

    [Fact]
    public void SubmitTalk_Registered_CarriesTalkTalkTypeAndSubmission()
    {
        var conference = CreateCallForSpeakers();
        var talkId = new TalkId(GuidV7.NewGuid());
        var talkTypeId = conference.TalkTypes[0].Id;
        var before = DateTimeOffset.UtcNow;

        conference.SubmitTalk(talkId, talkTypeId, Today, new SubmissionVersion(7));

        var registered = SingleEvent<TalkSubmissionRegisteredEvent>(conference);
        AssertRaisedBy(conference, registered, before);
        Assert.Equal<Guid>(talkId.Value, registered.TalkId);
        Assert.Equal<Guid>(talkTypeId.Value, registered.TalkTypeId);
        Assert.Equal(7, registered.SubmissionVersion);
    }

    [Fact]
    public void SubmitTalk_TurnedAway_CarriesReasonAndSubmission()
    {
        var conference = CreateDraft();
        var talkId = new TalkId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        conference.SubmitTalk(
            talkId,
            new TalkTypeId(GuidV7.NewGuid()),
            Today,
            new SubmissionVersion(3)
        );

        var rejected = SingleEvent<TalkSubmissionRejectedEvent>(conference);
        AssertRaisedBy(conference, rejected, before);
        Assert.Equal<Guid>(talkId.Value, rejected.TalkId);
        Assert.Contains("not accepting", rejected.Reason);
        Assert.Equal(
            nameof(SubmissionRejectionReason.NotAcceptingSubmissions),
            rejected.ReasonCode
        );
        Assert.Equal(3, rejected.SubmissionVersion);
    }

    [Fact]
    public void WithdrawTalk_GivenBack_CarriesTalkAndRequest()
    {
        var (conference, talkId) = CreateWithSubmittedTalk();
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        conference.WithdrawTalk(talkId, requestId);

        var withdrawn = SingleEvent<TalkSubmissionWithdrawnEvent>(conference);
        AssertRaisedBy(conference, withdrawn, before);
        Assert.Equal<Guid>(talkId.Value, withdrawn.TalkId);
        Assert.Equal<Guid?>(requestId.Value, withdrawn.RequestId);
    }

    [Fact]
    public void WithdrawTalk_Refused_CarriesTalkAndRequest()
    {
        var (conference, talkId) = CreateWithSubmittedTalk();
        conference.AcceptTalk(talkId);
        conference.ClearUncommittedEvents();
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());
        var before = DateTimeOffset.UtcNow;

        conference.WithdrawTalk(talkId, requestId);

        var refused = SingleEvent<TalkWithdrawalRefusedEvent>(conference);
        AssertRaisedBy(conference, refused, before);
        Assert.Equal<Guid>(talkId.Value, refused.TalkId);
        Assert.Equal<Guid>(requestId.Value, refused.RequestId);
    }

    [Fact]
    public void RejectTalk_CarriesTheReason()
    {
        var (conference, talkId) = CreateWithSubmittedTalk();
        var before = DateTimeOffset.UtcNow;

        conference.RejectTalk(talkId, new DecisionReason("Does not fit the program."));

        var rejected = SingleEvent<TalkRejectedEvent>(conference);
        AssertRaisedBy(conference, rejected, before);
        Assert.Equal<Guid>(talkId.Value, rejected.TalkId);
        Assert.Equal("Does not fit the program.", rejected.Reason);
    }

    [Fact]
    public void ReviewTalk_CarriesRatingAndComment()
    {
        var (conference, talkId) = CreateWithSubmittedTalk();
        var before = DateTimeOffset.UtcNow;

        conference.ReviewTalk(talkId, new ReviewRating(4), new ReviewComment("Strong abstract."));

        var reviewed = SingleEvent<TalkReviewedEvent>(conference);
        AssertRaisedBy(conference, reviewed, before);
        Assert.Equal<Guid>(talkId.Value, reviewed.TalkId);
        Assert.Equal(4, reviewed.Rating);
        Assert.Equal("Strong abstract.", reviewed.Comment);
    }

    [Fact]
    public void ScheduleTalk_WithRoom_CarriesPeriodAndRoom()
    {
        var (conference, talkId) = CreateWithSubmittedTalk();
        conference.AcceptTalk(talkId);
        conference.ClearUncommittedEvents();
        var roomId = conference.Rooms[0].Id;
        var before = DateTimeOffset.UtcNow;

        conference.ScheduleTalk(talkId, Slot, roomId);

        var events = conference.GetUncommittedEvents();
        Assert.Equal(2, events.Count);
        var scheduled = Assert.IsType<TalkScheduledEvent>(events[0]);
        AssertRaisedBy(conference, scheduled, before);
        Assert.Equal<Guid>(talkId.Value, scheduled.TalkId);
        Assert.Equal(Slot.Start, scheduled.TalkStart);
        Assert.Equal(Slot.End, scheduled.TalkEnd);
        var assigned = Assert.IsType<TalkAssignedToRoomEvent>(events[1]);
        AssertRaisedBy(conference, assigned, before);
        Assert.Equal<Guid>(talkId.Value, assigned.TalkId);
        Assert.Equal<Guid>(roomId.Value, assigned.RoomId);
        Assert.Equal("Main Hall", assigned.RoomName);
    }

    private static TEvent SingleEvent<TEvent>(ConferenceAggregate conference) =>
        Assert.IsType<TEvent>(Assert.Single(conference.GetUncommittedEvents()));

    private static void AssertRaisedBy(
        ConferenceAggregate conference,
        IDomainEvent @event,
        DateTimeOffset notBefore
    )
    {
        Assert.Equal<Guid>(conference.Id.Value, @event.AggregateId);
        Assert.InRange(@event.OccurredAt, notBefore, DateTimeOffset.UtcNow);
    }

    private static ConferenceAggregate CreateDraft()
    {
        var conference = ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("Test Conference"),
            new Time(FirstDay, LastDay),
            Venue,
            new OrganizerId(GuidV7.NewGuid()),
            Today
        );
        conference.ClearUncommittedEvents();
        return conference;
    }

    private static ConferenceAggregate CreateCallForSpeakers()
    {
        var conference = CreateDraft();
        conference.AddRoom(new RoomId(GuidV7.NewGuid()), new Text("Main Hall"));
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ClearUncommittedEvents();
        return conference;
    }

    private static (ConferenceAggregate Conference, TalkId TalkId) CreateWithSubmittedTalk()
    {
        var conference = CreateCallForSpeakers();
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, conference.TalkTypes[0].Id, Today, new SubmissionVersion(1));
        conference.ClearUncommittedEvents();
        return (conference, talkId);
    }
}
