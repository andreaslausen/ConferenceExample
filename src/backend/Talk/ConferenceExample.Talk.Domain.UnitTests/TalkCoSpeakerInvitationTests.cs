namespace ConferenceExample.Talk.Domain.UnitTests;

using ConferenceExample.Talk.Domain;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using Xunit;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

/// <summary>
/// A co-speaker joins a talk by invitation: the owner invites, the speaker accepts or declines, the
/// owner can withdraw the invitation. Until the speaker accepts, they are not part of the talk.
/// </summary>
public class TalkCoSpeakerInvitationTests
{
    [Fact]
    public void InviteCoSpeaker_RecordsTheInvitationAndRaisesEvent_ButNoCoSpeaker()
    {
        // Arrange
        var talk = CreateTalk();
        talk.ClearUncommittedEvents();
        var invited = new SpeakerId(GuidV7.NewGuid());

        // Act
        talk.InviteCoSpeaker(invited);

        // Assert
        Assert.Equal(invited, Assert.Single(talk.InvitedSpeakerIds));
        Assert.Empty(talk.CoSpeakerIds);
        var @event = Assert.IsType<CoSpeakerInvitedEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, @event.AggregateId);
        Assert.Equal(invited.Value.Value, @event.CoSpeakerId);
    }

    [Fact]
    public void InviteCoSpeaker_DoesNotChangeTheOwner()
    {
        var talk = CreateTalk();
        var owner = talk.SpeakerId;

        talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));

        Assert.Equal(owner, talk.SpeakerId);
    }

    [Fact]
    public void InviteCoSpeaker_TheOwner_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        talk.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => talk.InviteCoSpeaker(talk.SpeakerId));
        Assert.Contains("owns talk", exception.Message);
        Assert.Empty(talk.InvitedSpeakerIds);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void InviteCoSpeaker_ACoSpeaker_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        var coSpeaker = new SpeakerId(GuidV7.NewGuid());
        Join(talk, coSpeaker);
        talk.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => talk.InviteCoSpeaker(coSpeaker));
        Assert.Contains("already a co-speaker", exception.Message);
        Assert.Empty(talk.InvitedSpeakerIds);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void InviteCoSpeaker_AlreadyInvited_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        var invited = new SpeakerId(GuidV7.NewGuid());
        talk.InviteCoSpeaker(invited);
        talk.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => talk.InviteCoSpeaker(invited));
        Assert.Contains("already been invited", exception.Message);
        Assert.Single(talk.InvitedSpeakerIds);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void InviteCoSpeaker_UpToTheMaximum_Succeeds()
    {
        // Arrange
        var talk = CreateTalk();

        // Act
        for (var i = 0; i < TalkAggregate.MaxCoSpeakers; i++)
        {
            talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));
        }

        // Assert
        Assert.Equal(3, TalkAggregate.MaxCoSpeakers);
        Assert.Equal(3, talk.InvitedSpeakerIds.Count);
    }

    [Fact]
    public void InviteCoSpeaker_PendingInvitationsCountTowardsTheMaximum()
    {
        // Arrange
        var talk = CreateTalk();
        for (var i = 0; i < TalkAggregate.MaxCoSpeakers; i++)
        {
            talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));
        }
        talk.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()))
        );
        Assert.Contains("maximum of 3 co-speakers and invitations", exception.Message);
        Assert.Equal(3, talk.InvitedSpeakerIds.Count);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void InviteCoSpeaker_CoSpeakersAndInvitationsTogetherCountTowardsTheMaximum()
    {
        // Arrange
        var talk = CreateTalk();
        Join(talk, new SpeakerId(GuidV7.NewGuid()));
        Join(talk, new SpeakerId(GuidV7.NewGuid()));
        talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));

        // Act & Assert
        Assert.Throws<DomainException>(() => talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid())));
    }

    [Fact]
    public void InviteCoSpeaker_ThreeCoSpeakers_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        for (var i = 0; i < TalkAggregate.MaxCoSpeakers; i++)
        {
            Join(talk, new SpeakerId(GuidV7.NewGuid()));
        }

        // Act & Assert
        Assert.Throws<DomainException>(() => talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid())));
    }

    [Fact]
    public void AcceptCoSpeakerInvitation_MakesTheSpeakerACoSpeakerAndRaisesEvent()
    {
        // Arrange
        var talk = CreateTalk();
        var invited = new SpeakerId(GuidV7.NewGuid());
        var other = new SpeakerId(GuidV7.NewGuid());
        talk.InviteCoSpeaker(invited);
        talk.InviteCoSpeaker(other);
        talk.ClearUncommittedEvents();

        // Act
        talk.AcceptCoSpeakerInvitation(invited);

        // Assert
        Assert.Equal(invited, Assert.Single(talk.CoSpeakerIds));
        Assert.Equal(other, Assert.Single(talk.InvitedSpeakerIds));
        var @event = Assert.IsType<CoSpeakerAddedEvent>(Assert.Single(talk.GetUncommittedEvents()));
        Assert.Equal(talk.Id.Value.Value, @event.AggregateId);
        Assert.Equal(invited.Value.Value, @event.CoSpeakerId);
    }

    [Fact]
    public void AcceptCoSpeakerInvitation_WithoutInvitation_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));
        talk.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            talk.AcceptCoSpeakerInvitation(new SpeakerId(GuidV7.NewGuid()))
        );
        Assert.Contains("has not been invited", exception.Message);
        Assert.Empty(talk.CoSpeakerIds);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void AcceptCoSpeakerInvitation_Twice_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        var invited = new SpeakerId(GuidV7.NewGuid());
        Join(talk, invited);

        // Act & Assert
        Assert.Throws<DomainException>(() => talk.AcceptCoSpeakerInvitation(invited));
        Assert.Single(talk.CoSpeakerIds);
    }

    [Fact]
    public void DeclineCoSpeakerInvitation_RemovesTheInvitationAndRaisesEvent()
    {
        // Arrange
        var talk = CreateTalk();
        var invited = new SpeakerId(GuidV7.NewGuid());
        var other = new SpeakerId(GuidV7.NewGuid());
        talk.InviteCoSpeaker(invited);
        talk.InviteCoSpeaker(other);
        talk.ClearUncommittedEvents();

        // Act
        talk.DeclineCoSpeakerInvitation(invited);

        // Assert
        Assert.Equal(other, Assert.Single(talk.InvitedSpeakerIds));
        Assert.Empty(talk.CoSpeakerIds);
        var @event = Assert.IsType<CoSpeakerInvitationDeclinedEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, @event.AggregateId);
        Assert.Equal(invited.Value.Value, @event.CoSpeakerId);
    }

    [Fact]
    public void DeclineCoSpeakerInvitation_FreesThePlaceAndAllowsAnotherInvitation()
    {
        // Arrange
        var talk = CreateTalk();
        var first = new SpeakerId(GuidV7.NewGuid());
        talk.InviteCoSpeaker(first);
        talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));
        talk.InviteCoSpeaker(new SpeakerId(GuidV7.NewGuid()));

        // Act
        talk.DeclineCoSpeakerInvitation(first);
        talk.InviteCoSpeaker(first);

        // Assert
        Assert.Equal(3, talk.InvitedSpeakerIds.Count);
    }

    [Fact]
    public void DeclineCoSpeakerInvitation_WithoutInvitation_ThrowsDomainException()
    {
        // Arrange
        var talk = CreateTalk();
        talk.ClearUncommittedEvents();

        // Act & Assert
        var exception = Assert.Throws<DomainException>(() =>
            talk.DeclineCoSpeakerInvitation(new SpeakerId(GuidV7.NewGuid()))
        );
        Assert.Contains("has not been invited", exception.Message);
        Assert.Empty(talk.GetUncommittedEvents());
    }

    [Fact]
    public void RemoveCoSpeaker_PendingInvitation_WithdrawsItAndRaisesEvent()
    {
        // Arrange
        var talk = CreateTalk();
        var invited = new SpeakerId(GuidV7.NewGuid());
        var other = new SpeakerId(GuidV7.NewGuid());
        talk.InviteCoSpeaker(invited);
        talk.InviteCoSpeaker(other);
        talk.ClearUncommittedEvents();

        // Act
        talk.RemoveCoSpeaker(invited);

        // Assert
        Assert.Equal(other, Assert.Single(talk.InvitedSpeakerIds));
        Assert.Empty(talk.CoSpeakerIds);
        var @event = Assert.IsType<CoSpeakerInvitationWithdrawnEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, @event.AggregateId);
        Assert.Equal(invited.Value.Value, @event.CoSpeakerId);
    }

    [Fact]
    public void RemoveCoSpeaker_AfterAccepting_RemovesTheCoSpeaker()
    {
        // Arrange
        var talk = CreateTalk();
        var coSpeaker = new SpeakerId(GuidV7.NewGuid());
        Join(talk, coSpeaker);
        talk.ClearUncommittedEvents();

        // Act
        talk.RemoveCoSpeaker(coSpeaker);

        // Assert
        Assert.Empty(talk.CoSpeakerIds);
        Assert.IsType<CoSpeakerRemovedEvent>(Assert.Single(talk.GetUncommittedEvents()));
    }

    [Fact]
    public void LoadFromHistory_ReplaysInvitationsAndTheirAnswers()
    {
        // Arrange
        var talkId = GuidV7.NewGuid();
        var accepted = GuidV7.NewGuid();
        var declined = GuidV7.NewGuid();
        var withdrawn = GuidV7.NewGuid();
        var pending = GuidV7.NewGuid();
        var legacy = GuidV7.NewGuid();
        var events = new List<IDomainEvent>
        {
            new TalkCreatedEvent(
                talkId,
                DateTimeOffset.UtcNow,
                "Title",
                "Abstract",
                GuidV7.NewGuid(),
                []
            ),
            // A co-speaker of the time before invitations existed was simply added.
            new CoSpeakerAddedEvent(talkId, DateTimeOffset.UtcNow, legacy),
            new CoSpeakerInvitedEvent(talkId, DateTimeOffset.UtcNow, accepted),
            new CoSpeakerInvitedEvent(talkId, DateTimeOffset.UtcNow, declined),
            new CoSpeakerInvitedEvent(talkId, DateTimeOffset.UtcNow, withdrawn),
            new CoSpeakerInvitedEvent(talkId, DateTimeOffset.UtcNow, pending),
            new CoSpeakerAddedEvent(talkId, DateTimeOffset.UtcNow, accepted),
            new CoSpeakerInvitationDeclinedEvent(talkId, DateTimeOffset.UtcNow, declined),
            new CoSpeakerInvitationWithdrawnEvent(talkId, DateTimeOffset.UtcNow, withdrawn),
        };

        // Act
        var talk = TalkAggregate.LoadFromHistory(events);

        // Assert
        Assert.Equal(
            new List<SpeakerId> { new(legacy), new(accepted) },
            talk.CoSpeakerIds.ToList()
        );
        Assert.Equal(new SpeakerId(pending), Assert.Single(talk.InvitedSpeakerIds));
    }

    private static void Join(TalkAggregate talk, SpeakerId coSpeakerId)
    {
        talk.InviteCoSpeaker(coSpeakerId);
        talk.AcceptCoSpeakerInvitation(coSpeakerId);
    }

    private static TalkAggregate CreateTalk() =>
        TalkAggregate.Create(
            new TalkId(GuidV7.NewGuid()),
            new TalkTitle("Test Title"),
            new Abstract("Test Abstract"),
            [new TalkTag("Tag1")],
            new SpeakerId(GuidV7.NewGuid())
        );
}
