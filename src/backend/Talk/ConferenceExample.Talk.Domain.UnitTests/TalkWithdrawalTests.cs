namespace ConferenceExample.Talk.Domain.UnitTests;

using System.Text.Json;
using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using Xunit;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

public class TalkWithdrawalTests
{
    private static readonly TalkTypeId TalkType = new(GuidV7.NewGuid());

    [Fact]
    public void RequestWithdrawal_KeepsTheSubmissionAndRaisesEvent()
    {
        // Arrange
        var (talk, conferenceId, otherConferenceId) = CreateSubmittedTalk();

        // Act
        talk.RequestWithdrawal(conferenceId);

        // Assert
        var requested = Assert.IsType<TalkWithdrawalRequestedEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, requested.AggregateId);
        Assert.Equal(conferenceId.Value.Value, requested.ConferenceId);
        Assert.NotEqual(Guid.Empty, requested.RequestId);
        Assert.Equal(
            requested.RequestId,
            Submission(talk, conferenceId).WithdrawalRequestId!.Value.Value
        );
        Assert.Null(Submission(talk, otherConferenceId).WithdrawalRequestId);
    }

    [Fact]
    public void RequestWithdrawal_WhileTheAnswerIsOutstanding_RaisesNothing()
    {
        // Arrange
        var (talk, conferenceId, _) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);

        // Act
        talk.RequestWithdrawal(conferenceId);

        // Assert
        Assert.Empty(talk.GetUncommittedEvents());
        Assert.Equal(requestId, Submission(talk, conferenceId).WithdrawalRequestId);
    }

    [Fact]
    public void RequestWithdrawal_WithoutSubmission_ThrowsDomainException()
    {
        // Arrange
        var (talk, _, _) = CreateSubmittedTalk();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            talk.RequestWithdrawal(new ConferenceId(GuidV7.NewGuid()))
        );
        Assert.Contains("has not been submitted", exception.Message);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void ConfirmWithdrawal_ForgetsTheSubmissionAndRaisesEvent()
    {
        // Arrange
        var (talk, conferenceId, otherConferenceId) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);

        // Act
        talk.ConfirmWithdrawal(conferenceId, requestId);

        // Assert
        Assert.Equal(otherConferenceId, Assert.Single(talk.Submissions).ConferenceId);
        var withdrawn = Assert.IsType<TalkWithdrawnFromConferenceEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, withdrawn.AggregateId);
        Assert.Equal(conferenceId.Value.Value, withdrawn.ConferenceId);
        Assert.Equal(requestId.Value.Value, withdrawn.RequestId);
    }

    [Fact]
    public void ConfirmWithdrawal_OfADeletedTalk_ForgetsTheSubmission()
    {
        // Arrange
        var (talk, conferenceId, _) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);
        talk.Delete();

        // Act
        talk.ConfirmWithdrawal(conferenceId, requestId);

        // Assert
        Assert.DoesNotContain(talk.Submissions, s => s.ConferenceId == conferenceId);
    }

    [Fact]
    public void ConfirmWithdrawal_ThenSubmitAgain_Succeeds()
    {
        // Arrange
        var (talk, conferenceId, _) = CreateSubmittedTalk();
        talk.ConfirmWithdrawal(conferenceId, Request(talk, conferenceId));

        // Act
        talk.SubmitToConference(conferenceId, TalkType);

        // Assert
        Assert.Null(Submission(talk, conferenceId).WithdrawalRequestId);
    }

    [Fact]
    public void KeepSubmission_EndsTheRequestAndRaisesEvent()
    {
        // Arrange
        var (talk, conferenceId, _) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);

        // Act
        talk.KeepSubmission(conferenceId, requestId);

        // Assert
        var kept = Assert.IsType<TalkSubmissionKeptEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, kept.AggregateId);
        Assert.Equal(conferenceId.Value.Value, kept.ConferenceId);
        Assert.Equal(requestId.Value.Value, kept.RequestId);
        Assert.Null(Submission(talk, conferenceId).WithdrawalRequestId);
    }

    [Fact]
    public void RequestWithdrawal_AfterTheConferenceKeptTheTalk_RaisesANewRequest()
    {
        // Arrange
        var (talk, conferenceId, _) = CreateSubmittedTalk();
        var firstRequestId = Request(talk, conferenceId);
        talk.KeepSubmission(conferenceId, firstRequestId);

        // Act
        var secondRequestId = Request(talk, conferenceId);

        // Assert
        Assert.NotEqual(firstRequestId, secondRequestId);
    }

    public static TheoryData<
        string,
        Action<TalkAggregate, ConferenceId, WithdrawalRequestId>
    > Answers =>
        new()
        {
            { "ConfirmWithdrawal", (talk, c, r) => talk.ConfirmWithdrawal(c, r) },
            { "KeepSubmission", (talk, c, r) => talk.KeepSubmission(c, r) },
        };

    [Theory]
    [MemberData(nameof(Answers))]
    public void Answer_ToAnotherRequest_ChangesNothing(
        string answer,
        Action<TalkAggregate, ConferenceId, WithdrawalRequestId> apply
    )
    {
        // Arrange
        var (talk, conferenceId, otherConferenceId) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);

        // Act - the wrong request, and the right request for the wrong conference
        apply(talk, conferenceId, new WithdrawalRequestId(GuidV7.NewGuid()));
        apply(talk, otherConferenceId, requestId);

        // Assert
        Assert.True(talk.GetUncommittedEvents().Count == 0, answer);
        Assert.Equal(2, talk.Submissions.Count);
        Assert.Equal(requestId, Submission(talk, conferenceId).WithdrawalRequestId);
    }

    [Theory]
    [MemberData(nameof(Answers))]
    public void Answer_DeliveredTwice_RaisesTheEventOnlyOnce(
        string answer,
        Action<TalkAggregate, ConferenceId, WithdrawalRequestId> apply
    )
    {
        // Arrange
        var (talk, conferenceId, _) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);

        // Act
        apply(talk, conferenceId, requestId);
        apply(talk, conferenceId, requestId);

        // Assert
        Assert.True(talk.GetUncommittedEvents().Count == 1, answer);
    }

    [Fact]
    public void LoadFromHistory_WithdrawalStoredWithoutRequestId_ForgetsTheSubmission()
    {
        // Arrange - as stored before withdrawing needed the conference's confirmation
        var (source, conferenceId, otherConferenceId) = CreateSubmittedTalk(clear: false);
        var stored = JsonSerializer.Deserialize<TalkWithdrawnFromConferenceEvent>(
            $$"""
            {"AggregateId":"{{source.Id.Value.Value}}","OccurredAt":"2026-05-01T00:00:00+00:00","ConferenceId":"{{conferenceId.Value.Value}}"}
            """
        )!;

        // Act
        var talk = TalkAggregate.LoadFromHistory([.. source.GetUncommittedEvents(), stored]);

        // Assert
        Assert.Null(stored.RequestId);
        Assert.Equal(otherConferenceId, Assert.Single(talk.Submissions).ConferenceId);
    }

    [Fact]
    public void LoadFromHistory_OutstandingRequest_IsStillOutstanding()
    {
        // Arrange
        var (source, conferenceId, _) = CreateSubmittedTalk(clear: false);
        source.RequestWithdrawal(conferenceId);

        // Act
        var talk = TalkAggregate.LoadFromHistory(source.GetUncommittedEvents());

        // Assert
        Assert.Equal(
            Submission(source, conferenceId).WithdrawalRequestId,
            Submission(talk, conferenceId).WithdrawalRequestId
        );
    }

    private static (
        TalkAggregate Talk,
        ConferenceId ConferenceId,
        ConferenceId OtherConferenceId
    ) CreateSubmittedTalk(bool clear = true)
    {
        var talk = TalkAggregate.Create(
            new TalkId(GuidV7.NewGuid()),
            new TalkTitle("Test Title"),
            new Abstract("Test Abstract"),
            [],
            new SpeakerId(GuidV7.NewGuid())
        );
        var conferenceId = new ConferenceId(GuidV7.NewGuid());
        var otherConferenceId = new ConferenceId(GuidV7.NewGuid());
        talk.SubmitToConference(otherConferenceId, TalkType);
        talk.SubmitToConference(conferenceId, TalkType);
        if (clear)
        {
            talk.ClearUncommittedEvents();
        }

        return (talk, conferenceId, otherConferenceId);
    }

    private static WithdrawalRequestId Request(TalkAggregate talk, ConferenceId conferenceId)
    {
        talk.RequestWithdrawal(conferenceId);
        var requestId = Submission(talk, conferenceId).WithdrawalRequestId!;
        talk.ClearUncommittedEvents();
        return requestId;
    }

    private static TalkSubmission Submission(TalkAggregate talk, ConferenceId conferenceId) =>
        talk.Submissions.Single(s => s.ConferenceId == conferenceId);
}
