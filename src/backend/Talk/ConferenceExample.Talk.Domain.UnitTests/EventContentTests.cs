using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

namespace ConferenceExample.Talk.Domain.UnitTests;

/// <summary>
/// Events are what gets stored, so every field of an event has to carry what the aggregate was told.
/// </summary>
public class EventContentTests
{
    [Fact]
    public void EditDetails_CarriesLanguageLevelAndNotes()
    {
        var talk = CreateTalk();
        var before = DateTimeOffset.UtcNow;

        talk.EditDetails(
            new TalkDetails(TalkLanguage.German, TalkLevel.Expert, new OrganizerNotes("Notes"))
        );

        var edited = SingleEvent<TalkDetailsEditedEvent>(talk);
        AssertRaisedBy(talk, edited, before);
        Assert.Equal(nameof(TalkLanguage.German), edited.Language);
        Assert.Equal(nameof(TalkLevel.Expert), edited.Level);
        Assert.Equal("Notes", edited.OrganizerNotes);
    }

    [Fact]
    public void DeclineCoSpeakerInvitation_CarriesTheSpeaker()
    {
        var talk = CreateTalk();
        var invited = Invite(talk);
        var before = DateTimeOffset.UtcNow;

        talk.DeclineCoSpeakerInvitation(invited);

        var declined = SingleEvent<CoSpeakerInvitationDeclinedEvent>(talk);
        AssertRaisedBy(talk, declined, before);
        Assert.Equal<Guid>(invited.Value, declined.CoSpeakerId);
    }

    [Fact]
    public void RemoveCoSpeaker_OpenInvitation_CarriesTheSpeaker()
    {
        var talk = CreateTalk();
        var invited = Invite(talk);
        var before = DateTimeOffset.UtcNow;

        talk.RemoveCoSpeaker(invited);

        var withdrawn = SingleEvent<CoSpeakerInvitationWithdrawnEvent>(talk);
        AssertRaisedBy(talk, withdrawn, before);
        Assert.Equal<Guid>(invited.Value, withdrawn.CoSpeakerId);
    }

    [Fact]
    public void RequestWithdrawal_CarriesConferenceAndRequest()
    {
        var (talk, conferenceId) = CreateSubmittedTalk();
        var before = DateTimeOffset.UtcNow;

        talk.RequestWithdrawal(conferenceId);

        var requested = SingleEvent<TalkWithdrawalRequestedEvent>(talk);
        AssertRaisedBy(talk, requested, before);
        Assert.Equal<Guid>(conferenceId.Value, requested.ConferenceId);
        Assert.NotEqual(Guid.Empty, requested.RequestId);
    }

    [Fact]
    public void ConfirmWithdrawal_CarriesConferenceAndRequest()
    {
        var (talk, conferenceId) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);
        var before = DateTimeOffset.UtcNow;

        talk.ConfirmWithdrawal(conferenceId, requestId);

        var withdrawn = SingleEvent<TalkWithdrawnFromConferenceEvent>(talk);
        AssertRaisedBy(talk, withdrawn, before);
        Assert.Equal<Guid>(conferenceId.Value, withdrawn.ConferenceId);
        Assert.Equal<Guid?>(requestId.Value, withdrawn.RequestId);
    }

    [Fact]
    public void KeepSubmission_CarriesConferenceAndRequest()
    {
        var (talk, conferenceId) = CreateSubmittedTalk();
        var requestId = Request(talk, conferenceId);
        var before = DateTimeOffset.UtcNow;

        talk.KeepSubmission(conferenceId, requestId);

        var kept = SingleEvent<TalkSubmissionKeptEvent>(talk);
        AssertRaisedBy(talk, kept, before);
        Assert.Equal<Guid>(conferenceId.Value, kept.ConferenceId);
        Assert.Equal<Guid>(requestId.Value, kept.RequestId);
    }

    private static TEvent SingleEvent<TEvent>(TalkAggregate talk) =>
        Assert.IsType<TEvent>(Assert.Single(talk.GetUncommittedEvents()));

    private static void AssertRaisedBy(
        TalkAggregate talk,
        IDomainEvent @event,
        DateTimeOffset notBefore
    )
    {
        Assert.Equal<Guid>(talk.Id.Value, @event.AggregateId);
        Assert.InRange(@event.OccurredAt, notBefore, DateTimeOffset.UtcNow);
    }

    private static TalkAggregate CreateTalk()
    {
        var talk = TalkAggregate.Create(
            new TalkId(GuidV7.NewGuid()),
            new TalkTitle("Test Title"),
            new Abstract("Test Abstract"),
            [],
            new SpeakerId(GuidV7.NewGuid())
        );
        talk.ClearUncommittedEvents();
        return talk;
    }

    private static SpeakerId Invite(TalkAggregate talk)
    {
        var invited = new SpeakerId(GuidV7.NewGuid());
        talk.InviteCoSpeaker(invited);
        talk.ClearUncommittedEvents();
        return invited;
    }

    private static (TalkAggregate Talk, ConferenceId ConferenceId) CreateSubmittedTalk()
    {
        var talk = CreateTalk();
        var conferenceId = new ConferenceId(GuidV7.NewGuid());
        talk.SubmitToConference(conferenceId, new TalkTypeId(GuidV7.NewGuid()));
        talk.ClearUncommittedEvents();
        return (talk, conferenceId);
    }

    private static WithdrawalRequestId Request(TalkAggregate talk, ConferenceId conferenceId)
    {
        talk.RequestWithdrawal(conferenceId);
        talk.ClearUncommittedEvents();
        return talk.Submissions.Single().WithdrawalRequestId!;
    }
}
