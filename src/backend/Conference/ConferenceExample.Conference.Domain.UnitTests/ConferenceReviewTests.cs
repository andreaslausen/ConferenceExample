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
/// The organizer's internal review of a submission (rating and comment) travels on an event, does
/// not touch the decision and stays possible after the program is published.
/// </summary>
public class ConferenceReviewTests
{
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ReviewTalk_RatingAndComment_PutsBothOnTheEvent()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();

        conference.ReviewTalk(
            talkId,
            new ReviewRating(4),
            new ReviewComment("Strong abstract, speaker is new.")
        );

        var reviewed = Assert.IsType<TalkReviewedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(4, reviewed.Rating);
        Assert.Equal("Strong abstract, speaker is new.", reviewed.Comment);
        Assert.Equal<Guid>(talkId.Value, reviewed.TalkId);
        Assert.Equal<Guid>(conference.Id.Value, reviewed.AggregateId);
    }

    [Fact]
    public void ReviewTalk_RatingOnly_LeavesTheCommentEmpty()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();

        conference.ReviewTalk(talkId, new ReviewRating(2), null);

        var reviewed = Assert.IsType<TalkReviewedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(2, reviewed.Rating);
        Assert.Null(reviewed.Comment);
    }

    [Fact]
    public void ReviewTalk_CommentOnly_LeavesTheRatingEmpty()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();

        conference.ReviewTalk(talkId, null, new ReviewComment("Ask about the demo."));

        var reviewed = Assert.IsType<TalkReviewedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Null(reviewed.Rating);
        Assert.Equal("Ask about the demo.", reviewed.Comment);
    }

    [Fact]
    public void ReviewTalk_NeitherRatingNorComment_RaisesAnEmptyReviewThatTakesItBack()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();

        conference.ReviewTalk(talkId, null, null);

        var reviewed = Assert.IsType<TalkReviewedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Null(reviewed.Rating);
        Assert.Null(reviewed.Comment);
    }

    [Fact]
    public void ReviewTalk_UnknownTalk_ThrowsNotPartOfConference()
    {
        var (conference, _) = CreateConferenceWithSubmittedTalk();

        Assert.Throws<NotPartOfConferenceException>(() =>
            conference.ReviewTalk(new TalkId(GuidV7.NewGuid()), new ReviewRating(3), null)
        );
    }

    [Fact]
    public void ReviewTalk_DoesNotChangeTheDecision()
    {
        var (conference, talkId) = CreateConferenceWithSubmittedTalk();
        conference.RejectTalk(talkId);

        conference.ReviewTalk(talkId, new ReviewRating(1), null);

        Assert.Equal(TalkStatus.Rejected, conference.Talks[0].Status);
    }

    [Fact]
    public void ReviewTalk_ProgramPublished_StillWorks()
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
        conference.ClearUncommittedEvents();

        conference.ReviewTalk(talkId, new ReviewRating(5), new ReviewComment("Great."));

        Assert.IsType<TalkReviewedEvent>(Assert.Single(conference.GetUncommittedEvents()));
    }

    [Fact]
    public void LoadFromHistory_ReviewEvent_IsReadWithoutError()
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
            new TalkReviewedEvent(conferenceId, Today, talkId, 3, "Maybe."),
        ]);

        Assert.Equal(TalkStatus.Submitted, Assert.Single(conference.Talks).Status);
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
