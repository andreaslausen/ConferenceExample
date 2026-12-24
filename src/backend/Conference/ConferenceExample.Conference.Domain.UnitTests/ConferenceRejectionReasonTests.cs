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
/// The organizer may give a reason when rejecting a talk. It travels on the event, and a rejection
/// stays possible without one, as before.
/// </summary>
public class ConferenceRejectionReasonTests
{
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RejectTalk_WithReason_PutsTheReasonOnTheEvent()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();

        conference.RejectTalk(talkId, new DecisionReason("Not a fit for this conference."));

        var rejected = Assert.IsType<TalkRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal("Not a fit for this conference.", rejected.Reason);
        Assert.Equal<Guid>(talkId.Value, rejected.TalkId);
        Assert.Equal(TalkStatus.Rejected, conference.Talks[0].Status);
    }

    [Fact]
    public void RejectTalk_WithoutReason_LeavesTheReasonOnTheEventEmpty()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();

        conference.RejectTalk(talkId);

        var rejected = Assert.IsType<TalkRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Null(rejected.Reason);
        Assert.Equal(TalkStatus.Rejected, conference.Talks[0].Status);
    }

    [Fact]
    public void RejectTalk_ProgramPublished_StillThrowsWithAReason()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();
        var roomId = new RoomId(GuidV7.NewGuid());
        conference.AddRoom(roomId, new Text("Main Hall"));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(
            talkId,
            new Time(
                new DateTimeOffset(2027, 5, 18, 9, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2027, 5, 18, 10, 0, 0, TimeSpan.Zero)
            ),
            roomId
        );
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        conference.ChangeStatus(ConferenceStatus.ProgramPublished);

        Assert.Throws<DomainException>(() =>
            conference.RejectTalk(talkId, new DecisionReason("Too late."))
        );
    }

    [Fact]
    public void LoadFromHistory_RejectionStoredBeforeReasonsExisted_ReadsAsRejected()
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
            new TalkRejectedEvent(conferenceId, Today, talkId),
        ]);

        Assert.Equal(TalkStatus.Rejected, Assert.Single(conference.Talks).Status);
    }

    private static (
        ConferenceAggregate Conference,
        TalkId TalkId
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
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Today, new SubmissionVersion(1));
        conference.ClearUncommittedEvents();
        return (conference, talkId);
    }
}
