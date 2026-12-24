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
/// The waiting list is a third decision next to accepting and rejecting: the talk is not part of
/// the program and cannot be planned, the organizer can still decide either way, and the lock of the
/// published program applies as for the other decisions.
/// </summary>
public class ConferenceWaitlistTests
{
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly Time Slot = new(
        new DateTimeOffset(2027, 5, 18, 9, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 5, 18, 10, 0, 0, TimeSpan.Zero)
    );

    [Fact]
    public void WaitlistTalk_SubmittedTalk_RaisesEventAndSetsStatus()
    {
        var (conference, talkId, _) = CreateConferenceWithSubmittedTalk();

        conference.WaitlistTalk(talkId);

        var waitlisted = Assert.IsType<TalkWaitlistedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal<Guid>(talkId.Value, waitlisted.TalkId);
        Assert.Equal<Guid>(conference.Id.Value, waitlisted.AggregateId);
        Assert.Equal(TalkStatus.Waitlisted, conference.Talks[0].Status);
    }

    [Fact]
    public void WaitlistTalk_UnknownTalk_ThrowsNotPartOfConference()
    {
        var (conference, _, _) = CreateConferenceWithSubmittedTalk();

        Assert.Throws<NotPartOfConferenceException>(() =>
            conference.WaitlistTalk(new TalkId(GuidV7.NewGuid()))
        );
    }

    [Fact]
    public void WaitlistTalk_AcceptedTalk_MovesItBackToTheWaitingList()
    {
        var (conference, talkId, _) = CreateConferenceWithSubmittedTalk();
        conference.AcceptTalk(talkId);

        conference.WaitlistTalk(talkId);

        Assert.Equal(TalkStatus.Waitlisted, conference.Talks[0].Status);
    }

    [Fact]
    public void AcceptTalk_WaitlistedTalk_AcceptsIt()
    {
        var (conference, talkId, _) = CreateConferenceWithSubmittedTalk();
        conference.WaitlistTalk(talkId);

        conference.AcceptTalk(talkId);

        Assert.Equal(TalkStatus.Accepted, conference.Talks[0].Status);
    }

    [Fact]
    public void RejectTalk_WaitlistedTalk_RejectsIt()
    {
        var (conference, talkId, _) = CreateConferenceWithSubmittedTalk();
        conference.WaitlistTalk(talkId);

        conference.RejectTalk(talkId);

        Assert.Equal(TalkStatus.Rejected, conference.Talks[0].Status);
    }

    [Fact]
    public void ScheduleTalk_WaitlistedTalk_ThrowsDomainException()
    {
        var (conference, talkId, _) = CreateConferenceWithSubmittedTalk();
        conference.WaitlistTalk(talkId);

        var exception = Assert.Throws<DomainException>(() => conference.ScheduleTalk(talkId, Slot));
        Assert.Contains("Waitlisted", exception.Message);
    }

    [Fact]
    public void AssignTalkToRoom_WaitlistedTalk_ThrowsDomainException()
    {
        var (conference, talkId, roomId) = CreateConferenceWithSubmittedTalk();
        conference.WaitlistTalk(talkId);

        Assert.Throws<DomainException>(() => conference.AssignTalkToRoom(talkId, roomId));
    }

    [Fact]
    public void ScheduleTalk_RoomHeldByATalkWaitlistedLater_IsFreeAgain()
    {
        var (conference, firstId, roomId) = CreateConferenceWithSubmittedTalk();
        var secondId = SubmitAnotherTalk(conference);
        conference.AcceptTalk(firstId);
        conference.ScheduleTalk(firstId, Slot, roomId);
        conference.AcceptTalk(secondId);

        conference.WaitlistTalk(firstId);

        conference.ScheduleTalk(secondId, Slot, roomId);
        Assert.Equal(roomId, conference.Talks[1].Room?.Id);
    }

    [Fact]
    public void ChangeStatus_ProgramPublishedWithOnlyAWaitlistedTalk_ThrowsDomainException()
    {
        var (conference, talkId, _) = CreateConferenceWithSubmittedTalk();
        conference.WaitlistTalk(talkId);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        var exception = Assert.Throws<DomainException>(() =>
            conference.ChangeStatus(ConferenceStatus.ProgramPublished)
        );
        Assert.Contains("at least one accepted talk", exception.Message);
    }

    [Fact]
    public void ChangeStatus_ProgramPublishedWithAWaitlistedTalkBesideAScheduledOne_Succeeds()
    {
        var (conference, firstId, roomId) = CreateConferenceWithSubmittedTalk();
        var secondId = SubmitAnotherTalk(conference);
        conference.AcceptTalk(firstId);
        conference.ScheduleTalk(firstId, Slot, roomId);
        conference.WaitlistTalk(secondId);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        Assert.Equal(ConferenceStatus.ProgramPublished, conference.Status);
    }

    [Fact]
    public void WaitlistTalk_ProgramPublished_ThrowsDomainException()
    {
        var (conference, talkId, roomId) = CreateConferenceWithSubmittedTalk();
        var secondId = SubmitAnotherTalk(conference);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, Slot, roomId);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        var exception = Assert.Throws<DomainException>(() => conference.WaitlistTalk(secondId));
        Assert.Contains("waiting list", exception.Message);
    }

    [Fact]
    public void WithdrawTalk_WaitlistedTalkOfPublishedProgram_IsStillWithdrawable()
    {
        var (conference, talkId, roomId) = CreateConferenceWithSubmittedTalk();
        var secondId = SubmitAnotherTalk(conference);
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, Slot, roomId);
        conference.WaitlistTalk(secondId);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        conference.WithdrawTalk(secondId, new WithdrawalRequestId(GuidV7.NewGuid()));

        Assert.Single(conference.Talks);
    }

    [Fact]
    public void LoadFromHistory_WaitlistedEvent_ReadsAsWaitlisted()
    {
        var conferenceId = GuidV7.NewGuid();
        var talkTypeId = GuidV7.NewGuid();
        var talkId = GuidV7.NewGuid();

        var conference = ConferenceAggregate.LoadFromHistory([
            new ConferenceCreatedEvent(
                conferenceId,
                Today,
                "Test Conference",
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                GuidV7.NewGuid(),
                nameof(ConferenceStatus.CallForSpeakers)
            ),
            new TalkTypeDefinedEvent(conferenceId, Today, talkTypeId, "Talk", 45),
            new TalkSubmissionRegisteredEvent(conferenceId, Today, talkId, talkTypeId),
            new TalkWaitlistedEvent(conferenceId, Today, talkId),
        ]);

        Assert.Equal(TalkStatus.Waitlisted, Assert.Single(conference.Talks).Status);
    }

    private static TalkId SubmitAnotherTalk(ConferenceAggregate conference)
    {
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, conference.TalkTypes[0].Id, Today, new SubmissionVersion(1));
        return talkId;
    }

    private static (
        ConferenceAggregate Conference,
        TalkId TalkId,
        RoomId RoomId
    ) CreateConferenceWithSubmittedTalk()
    {
        var conference = ConferenceAggregate.Create(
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
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, conference.TalkTypes[0].Id, Today, new SubmissionVersion(1));
        conference.ClearUncommittedEvents();
        return (conference, talkId, roomId);
    }
}
