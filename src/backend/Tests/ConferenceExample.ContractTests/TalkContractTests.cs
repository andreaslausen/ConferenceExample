using ConferenceExample.EventStore;
using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Persistence.IntegrationEvents;
using Consumer = ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

namespace ConferenceExample.ContractTests;

/// <summary>
/// What the Talk BC publishes when something is done to a talk, read the way the Conference BC reads
/// it.
/// </summary>
public class TalkContractTests
{
    private readonly ConferenceId _conferenceId = new(GuidV7.NewGuid());
    private readonly TalkTypeId _talkTypeId = new(GuidV7.NewGuid());
    private readonly SpeakerId _speakerId = new(GuidV7.NewGuid());

    [Fact]
    public void SubmittingATalk_PublishesWhatWasSubmitted()
    {
        var talk = NewTalk();
        talk.ClearUncommittedEvents();
        talk.SubmitToConference(_conferenceId, _talkTypeId);

        var submitted = Publish(talk).Read<Consumer.TalkSubmittedIntegrationEvent>();

        Assert.Equal((Guid)talk.Id.Value.Value, submitted.TalkId);
        Assert.Equal((Guid)_conferenceId.Value.Value, submitted.ConferenceId);
        Assert.Equal((Guid)_talkTypeId.Value.Value, submitted.TalkTypeId);
        Assert.Equal((Guid)_speakerId.Value.Value, submitted.SpeakerId);
        Assert.Empty(submitted.CoSpeakerIds);
        Assert.Equal("Introduction to DDD", submitted.Title);
        Assert.Equal("Aggregates and more", submitted.Abstract);
        Assert.Equal(["ddd"], submitted.Tags);
        Assert.Null(submitted.Language);
        Assert.Null(submitted.Level);
        Assert.Null(submitted.OrganizerNotes);
        Assert.NotEqual(default, submitted.SubmittedAt);
        // The version of the talk stream event that submitted it.
        Assert.Equal(talk.Version + 1, submitted.SubmissionVersion);
    }

    [Fact]
    public void AskingForASubmissionBack_PublishesTheRequest()
    {
        var talk = NewTalk();
        talk.SubmitToConference(_conferenceId, _talkTypeId);
        talk.ClearUncommittedEvents();
        talk.RequestWithdrawal(_conferenceId);

        var request = Publish(talk).Read<Consumer.SubmissionWithdrawalRequestedIntegrationEvent>();

        Assert.Equal((Guid)talk.Id.Value.Value, request.TalkId);
        Assert.Equal((Guid)_conferenceId.Value.Value, request.ConferenceId);
        Assert.NotEqual(Guid.Empty, request.RequestId);
    }

    [Fact]
    public void CreatingAndEditingATalk_PublishesNothing()
    {
        var talk = NewTalk();
        talk.EditTitle(new TalkTitle("Event Sourcing"));

        Assert.Empty(Publish(talk));
    }

    private static IReadOnlyList<StoredEvent> Publish(TalkAggregate talk) =>
        TalkIntegrationEventTranslator.Translate(talk.GetUncommittedEvents(), talk.Version);

    private TalkAggregate NewTalk() =>
        TalkAggregate.Create(
            new TalkId(GuidV7.NewGuid()),
            new TalkTitle("Introduction to DDD"),
            new Abstract("Aggregates and more"),
            [new TalkTag("ddd")],
            _speakerId
        );
}
