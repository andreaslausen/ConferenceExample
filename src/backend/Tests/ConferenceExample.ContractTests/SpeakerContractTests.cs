using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.ValueObjects;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;
using ConferenceExample.Speaker.Persistence.IntegrationEvents;
using ConferenceConsumer = ConferenceExample.Conference.Persistence.IntegrationEvents.Consumed;
using SpeakerAggregate = ConferenceExample.Speaker.Domain.SpeakerManagement.Speaker;
using TalkConsumer = ConferenceExample.Talk.Persistence.IntegrationEvents.Consumed;

namespace ConferenceExample.ContractTests;

/// <summary>
/// What the Speaker BC publishes when a profile is created or changed, read the way the Talk and
/// the Conference BC read it.
/// </summary>
public class SpeakerContractTests
{
    private readonly UserId _userId = new(GuidV7.NewGuid());

    [Fact]
    public void CreatingAProfile_PublishesWhoseItIs()
    {
        var speaker = NewSpeaker();

        var profile = Publish(speaker).Read<TalkConsumer.SpeakerProfileChangedIntegrationEvent>();

        Assert.Equal((Guid)speaker.Id.Value.Value, profile.SpeakerId);
        Assert.Equal((Guid)_userId.Value.Value, profile.UserId);
    }

    [Fact]
    public void ChangingAProfile_PublishesTheProfileAsAWhole()
    {
        var speaker = NewSpeaker();
        speaker.ClearUncommittedEvents();
        speaker.UpdateProfile(
            new Name("Janet", "Doe"),
            new SpeakerBiography("Writes about events."),
            new SpeakerCompany("Acme"),
            SpeakerLinks.FromOptional("https://janet.example", ["https://blog.example"])
        );

        var profile = Publish(speaker)
            .Read<ConferenceConsumer.SpeakerProfileChangedIntegrationEvent>();

        Assert.Equal((Guid)speaker.Id.Value.Value, profile.SpeakerId);
        Assert.Equal("Janet", profile.FirstName);
        Assert.Equal("Doe", profile.LastName);
        Assert.Equal("Writes about events.", profile.Biography);
        Assert.Equal("Acme", profile.Company);
        Assert.Equal("https://janet.example", profile.Website);
        Assert.Equal(["https://blog.example"], profile.Links);
    }

    private static IReadOnlyList<StoredEvent> Publish(SpeakerAggregate speaker) =>
        SpeakerIntegrationEventTranslator.Translate(
            speaker,
            speaker.GetUncommittedEvents(),
            speaker.Version
        );

    private SpeakerAggregate NewSpeaker() =>
        SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            _userId,
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaks.")
        );
}
