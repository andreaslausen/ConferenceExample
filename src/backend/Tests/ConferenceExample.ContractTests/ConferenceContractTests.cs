using ConferenceExample.Conference.Domain;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.RoomManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Conference.Persistence.IntegrationEvents;
using ConferenceExample.EventStore;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;
using Consumer = ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.ContractTests;

/// <summary>
/// What the Conference BC publishes when something is done to a conference, read the way the Talk BC
/// reads it.
/// </summary>
public class ConferenceContractTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FirstDay = new(2030, 6, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Deadline = new(2030, 3, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly TalkId _talkId = new(GuidV7.NewGuid());
    private readonly TalkTypeId _talkTypeId = new(GuidV7.NewGuid());
    private readonly RoomId _roomId = new(GuidV7.NewGuid());

    [Fact]
    public void CreatingAConference_PublishesItsMasterData()
    {
        var conference = NewConference(Deadline);

        var changed = Publish(conference).Read<Consumer.ConferenceChangedIntegrationEvent>();

        Assert.Equal((Guid)conference.Id.Value.Value, changed.ConferenceId);
        Assert.Equal("DDD Days", changed.Name);
        Assert.Equal(nameof(ConferenceStatus.Draft), changed.Status);
        Assert.Equal(Deadline, changed.SubmissionDeadline);
    }

    [Fact]
    public void RenamingAndOpeningTheCall_PublishesTheStateAfterBothOnce()
    {
        var conference = ConferenceWithCallOpen(out _);
        conference.Rename(new Text("Event Sourcing Days"));
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);

        var messages = Publish(conference);

        var changed = messages.Read<Consumer.ConferenceChangedIntegrationEvent>();
        Assert.Equal("Event Sourcing Days", changed.Name);
        Assert.Equal(nameof(ConferenceStatus.CallForSpeakersClosed), changed.Status);
        Assert.Null(changed.SubmissionDeadline);
        Assert.Single(messages);
    }

    [Fact]
    public void TakingATalkIntoReview_PublishesTheReceipt()
    {
        var conference = ConferenceWithCallOpen(out var conferenceId);
        conference.SubmitTalk(_talkId, _talkTypeId, Now, new SubmissionVersion(3));

        var registered = Publish(conference).Read<Consumer.SubmissionRegisteredIntegrationEvent>();

        Assert.Equal(conferenceId, registered.ConferenceId);
        Assert.Equal((Guid)_talkId.Value.Value, registered.TalkId);
        Assert.Equal(3, registered.SubmissionVersion);
    }

    [Fact]
    public void TurningASubmissionAway_PublishesTheReason()
    {
        var conference = ConferenceWithCallOpen(out _);
        conference.SubmitTalk(
            _talkId,
            new TalkTypeId(GuidV7.NewGuid()),
            Now,
            new SubmissionVersion(3)
        );

        var rejected = Publish(conference).Read<Consumer.SubmissionRejectedIntegrationEvent>();

        Assert.Equal(3, rejected.SubmissionVersion);
        Assert.Equal(nameof(SubmissionRejectionReason.TalkTypeNotOffered), rejected.ReasonCode);
        Assert.NotEmpty(rejected.Reason);
    }

    [Fact]
    public void Deciding_PublishesTheDecisionAndTheReasonForARejection()
    {
        var conference = ConferenceWithSubmission();
        conference.RejectTalk(_talkId, new DecisionReason("No slot left"));

        var rejected = Publish(conference).Read<Consumer.SubmissionDecidedIntegrationEvent>();

        Assert.Equal((Guid)_talkId.Value.Value, rejected.TalkId);
        Assert.Equal(3, rejected.SubmissionVersion);
        Assert.Equal("Rejected", rejected.Decision);
        Assert.Equal("No slot left", rejected.Reason);
    }

    [Theory]
    [InlineData("Accepted")]
    [InlineData("Waitlisted")]
    public void Deciding_PublishesTheOtherDecisionsWithoutAReason(string decision)
    {
        var conference = ConferenceWithSubmission();
        if (decision == "Accepted")
            conference.AcceptTalk(_talkId);
        else
            conference.WaitlistTalk(_talkId);

        var decided = Publish(conference).Read<Consumer.SubmissionDecidedIntegrationEvent>();

        Assert.Equal(decision, decided.Decision);
        Assert.Null(decided.Reason);
    }

    [Fact]
    public void SchedulingIntoARoom_PublishesTimeAndRoomOnce()
    {
        var conference = ConferenceWithAcceptedTalk();
        var slot = new Time(FirstDay, FirstDay.AddHours(1));
        conference.ScheduleTalk(_talkId, slot, _roomId);

        var messages = Publish(conference);

        var schedule = messages.Read<Consumer.SubmissionScheduleChangedIntegrationEvent>();
        Assert.Equal((Guid)_talkId.Value.Value, schedule.TalkId);
        Assert.Equal(3, schedule.SubmissionVersion);
        Assert.Equal(slot.Start, schedule.SlotStart);
        Assert.Equal(slot.End, schedule.SlotEnd);
        Assert.Equal("Main Hall", schedule.RoomName);
        Assert.Single(messages);
    }

    [Fact]
    public void Unscheduling_PublishesThatNothingIsLeft()
    {
        var conference = ConferenceWithAcceptedTalk();
        conference.ScheduleTalk(_talkId, new Time(FirstDay, FirstDay.AddHours(1)), _roomId);
        conference.ClearUncommittedEvents();
        conference.UnscheduleTalk(_talkId);

        var schedule = Publish(conference)
            .Read<Consumer.SubmissionScheduleChangedIntegrationEvent>();

        Assert.Null(schedule.SlotStart);
        Assert.Null(schedule.SlotEnd);
        Assert.Null(schedule.RoomName);
    }

    [Fact]
    public void GivingASubmissionBack_PublishesTheAnswerToTheRequest()
    {
        var conference = ConferenceWithSubmission();
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());
        conference.WithdrawTalk(_talkId, requestId);

        var withdrawn = Publish(conference).Read<Consumer.SubmissionWithdrawnIntegrationEvent>();

        Assert.Equal((Guid)_talkId.Value.Value, withdrawn.TalkId);
        Assert.Equal((Guid)requestId.Value.Value, withdrawn.RequestId);
    }

    [Fact]
    public void KeepingAnAcceptedTalk_PublishesTheAnswerToTheRequest()
    {
        var conference = ConferenceWithAcceptedTalk();
        var requestId = new WithdrawalRequestId(GuidV7.NewGuid());
        conference.WithdrawTalk(_talkId, requestId);

        var refused = Publish(conference).Read<Consumer.WithdrawalRefusedIntegrationEvent>();

        Assert.Equal((Guid)_talkId.Value.Value, refused.TalkId);
        Assert.Equal((Guid)requestId.Value.Value, refused.RequestId);
    }

    [Fact]
    public void TheOrganizersReview_IsNotPublished()
    {
        var conference = ConferenceWithSubmission();
        conference.ReviewTalk(_talkId, new ReviewRating(4), new ReviewComment("Strong"));

        Assert.Empty(Publish(conference));
    }

    private static IReadOnlyList<StoredEvent> Publish(ConferenceAggregate conference) =>
        ConferenceIntegrationEventTranslator.Translate(
            conference,
            conference.GetUncommittedEvents(),
            conference.Version
        );

    private static ConferenceAggregate NewConference(DateTimeOffset? deadline = null) =>
        ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("DDD Days"),
            new Time(FirstDay, FirstDay.AddDays(2)),
            new Location(
                new Text("Congress Center"),
                new Address("Main Street 1", "Berlin", "Berlin", "10115", "Germany")
            ),
            new OrganizerId(GuidV7.NewGuid()),
            Now,
            submissionDeadline: deadline
        );

    // Each of these leaves no uncommitted events behind: they are the history before the action.
    private ConferenceAggregate ConferenceWithCallOpen(out Guid conferenceId)
    {
        var conference = NewConference();
        conference.DefineTalkType(_talkTypeId, new Text("Session"), 60);
        conference.AddRoom(_roomId, new Text("Main Hall"));
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.ClearUncommittedEvents();
        conferenceId = conference.Id.Value.Value;
        return conference;
    }

    private ConferenceAggregate ConferenceWithSubmission()
    {
        var conference = ConferenceWithCallOpen(out _);
        conference.SubmitTalk(_talkId, _talkTypeId, Now, new SubmissionVersion(3));
        conference.ClearUncommittedEvents();
        return conference;
    }

    private ConferenceAggregate ConferenceWithAcceptedTalk()
    {
        var conference = ConferenceWithSubmission();
        conference.AcceptTalk(_talkId);
        conference.ClearUncommittedEvents();
        return conference;
    }
}
