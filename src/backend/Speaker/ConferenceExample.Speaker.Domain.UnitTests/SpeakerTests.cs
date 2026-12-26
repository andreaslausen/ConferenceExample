using ConferenceExample.Speaker.Domain;
using ConferenceExample.Speaker.Domain.SpeakerManagement;
using ConferenceExample.Speaker.Domain.SpeakerManagement.Events;
using ConferenceExample.Speaker.Domain.ValueObjects;
using ConferenceExample.Speaker.Domain.ValueObjects.Ids;
using SpeakerAggregate = ConferenceExample.Speaker.Domain.SpeakerManagement.Speaker;

namespace ConferenceExample.Speaker.Domain.UnitTests;

public class SpeakerTests
{
    [Fact]
    public void Create_ValidParameters_InitializesProperties()
    {
        // Arrange
        var id = new SpeakerId(GuidV7.NewGuid());
        var userId = new UserId(GuidV7.NewGuid());
        var name = new Name("Jane", "Doe");
        var biography = new SpeakerBiography("Speaker bio");

        // Act
        var speaker = SpeakerAggregate.Create(id, userId, name, biography);

        // Assert
        Assert.Equal(id, speaker.Id);
        Assert.Equal(userId, speaker.UserId);
        Assert.Equal(name, speaker.Name);
        Assert.Equal(biography, speaker.Biography);
    }

    [Fact]
    public void Create_RaisesSpeakerProfileCreatedEventCarryingTheOwningAccount()
    {
        // Arrange
        var id = new SpeakerId(GuidV7.NewGuid());
        var userId = new UserId(GuidV7.NewGuid());

        // Act
        var speaker = SpeakerAggregate.Create(
            id,
            userId,
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio")
        );

        // Assert
        var @event = Assert.Single(speaker.GetUncommittedEvents());
        var created = Assert.IsType<SpeakerProfileCreatedEvent>(@event);
        Assert.Equal(id.Value.Value, created.AggregateId);
        Assert.Equal(userId.Value.Value, created.UserId);
        Assert.Equal("Jane", created.FirstName);
        Assert.Equal("Doe", created.LastName);
        Assert.Equal("Speaker bio", created.Biography);
    }

    [Fact]
    public void UpdateProfile_ChangesNameAndBiography()
    {
        // Arrange
        var speaker = CreateSpeaker();
        speaker.ClearUncommittedEvents();

        // Act
        speaker.UpdateProfile(new Name("John", "Smith"), new SpeakerBiography("Updated bio"));

        // Assert
        Assert.Equal(new Name("John", "Smith"), speaker.Name);
        Assert.Equal(new SpeakerBiography("Updated bio"), speaker.Biography);
    }

    [Fact]
    public void UpdateProfile_RaisesSpeakerProfileUpdatedEvent()
    {
        // Arrange
        var speaker = CreateSpeaker();
        speaker.ClearUncommittedEvents();

        // Act
        speaker.UpdateProfile(new Name("John", "Smith"), new SpeakerBiography("Updated bio"));

        // Assert
        var @event = Assert.Single(speaker.GetUncommittedEvents());
        var updated = Assert.IsType<SpeakerProfileUpdatedEvent>(@event);
        Assert.Equal(speaker.Id.Value.Value, updated.AggregateId);
        Assert.Equal("John", updated.FirstName);
        Assert.Equal("Smith", updated.LastName);
        Assert.Equal("Updated bio", updated.Biography);
    }

    [Fact]
    public void UpdateProfile_LeavesTheOwningAccountUntouched()
    {
        // Arrange
        var userId = new UserId(GuidV7.NewGuid());
        var speaker = SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            userId,
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio")
        );

        // Act
        speaker.UpdateProfile(new Name("John", "Smith"), new SpeakerBiography("Updated bio"));

        // Assert
        Assert.Equal(userId, speaker.UserId);
    }

    [Fact]
    public void Create_WithoutCompanyAndLinks_HasNone()
    {
        // Act
        var speaker = CreateSpeaker();

        // Assert
        Assert.Null(speaker.Company);
        Assert.Null(speaker.Links.Website);
        Assert.Empty(speaker.Links.Additional);
        var created = Assert.IsType<SpeakerProfileCreatedEvent>(
            Assert.Single(speaker.GetUncommittedEvents())
        );
        Assert.Null(created.Company);
        Assert.Null(created.Website);
        Assert.Empty(created.Links!);
    }

    [Fact]
    public void Create_WithCompanyAndLinks_KeepsThemAndRaisesThemWithTheEvent()
    {
        // Act
        var speaker = SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            new UserId(GuidV7.NewGuid()),
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio"),
            new SpeakerCompany("Example GmbH"),
            SpeakerLinks.FromOptional("https://example.com", ["https://blog.example.com"])
        );

        // Assert
        Assert.Equal("Example GmbH", speaker.Company?.Value);
        Assert.Equal("https://example.com", speaker.Links.Website?.Value);
        Assert.Equal("https://blog.example.com", Assert.Single(speaker.Links.Additional).Value);
        var created = Assert.IsType<SpeakerProfileCreatedEvent>(
            Assert.Single(speaker.GetUncommittedEvents())
        );
        Assert.Equal("Example GmbH", created.Company);
        Assert.Equal("https://example.com", created.Website);
        Assert.Equal(["https://blog.example.com"], created.Links);
    }

    [Fact]
    public void UpdateProfile_ReplacesCompanyAndLinksAsAWhole()
    {
        // Arrange
        var speaker = SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            new UserId(GuidV7.NewGuid()),
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio"),
            new SpeakerCompany("Example GmbH"),
            SpeakerLinks.FromOptional("https://example.com", ["https://blog.example.com"])
        );
        speaker.ClearUncommittedEvents();

        // Act
        speaker.UpdateProfile(
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio"),
            new SpeakerCompany("Other AG"),
            SpeakerLinks.FromOptional(null, ["https://social.example.com/jane"])
        );

        // Assert
        Assert.Equal("Other AG", speaker.Company?.Value);
        Assert.Null(speaker.Links.Website);
        Assert.Equal(
            "https://social.example.com/jane",
            Assert.Single(speaker.Links.Additional).Value
        );
        var updated = Assert.IsType<SpeakerProfileUpdatedEvent>(
            Assert.Single(speaker.GetUncommittedEvents())
        );
        Assert.Equal("Other AG", updated.Company);
        Assert.Null(updated.Website);
        Assert.Equal(["https://social.example.com/jane"], updated.Links);
    }

    [Fact]
    public void UpdateProfile_WithWebsite_SetsItOnTheProfileAndTheEvent()
    {
        // Arrange
        var speaker = SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            new UserId(GuidV7.NewGuid()),
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio")
        );
        speaker.ClearUncommittedEvents();

        // Act
        speaker.UpdateProfile(
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio"),
            links: SpeakerLinks.FromOptional("https://example.com", [])
        );

        // Assert
        Assert.Equal("https://example.com", speaker.Links.Website?.Value);
        var updated = Assert.IsType<SpeakerProfileUpdatedEvent>(
            Assert.Single(speaker.GetUncommittedEvents())
        );
        Assert.Equal("https://example.com", updated.Website);
    }

    [Fact]
    public void UpdateProfile_WithoutCompanyAndLinks_TakesThemAway()
    {
        // Arrange
        var speaker = SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            new UserId(GuidV7.NewGuid()),
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio"),
            new SpeakerCompany("Example GmbH"),
            SpeakerLinks.FromOptional("https://example.com", [])
        );
        speaker.ClearUncommittedEvents();

        // Act
        speaker.UpdateProfile(new Name("Jane", "Doe"), new SpeakerBiography("Speaker bio"));

        // Assert
        Assert.Null(speaker.Company);
        Assert.Null(speaker.Links.Website);
        Assert.Empty(speaker.Links.Additional);
        var updated = Assert.IsType<SpeakerProfileUpdatedEvent>(
            Assert.Single(speaker.GetUncommittedEvents())
        );
        Assert.Null(updated.Company);
        Assert.Null(updated.Website);
        Assert.Empty(updated.Links!);
    }

    [Fact]
    public void LoadFromHistory_ReplaysCompanyAndLinks()
    {
        // Arrange
        var speakerId = GuidV7.NewGuid();
        var created = new SpeakerProfileCreatedEvent(
            speakerId,
            DateTimeOffset.UtcNow,
            GuidV7.NewGuid(),
            "Jane",
            "Doe",
            "Speaker bio",
            "Example GmbH",
            "https://example.com",
            ["https://blog.example.com"]
        );
        var updated = new SpeakerProfileUpdatedEvent(
            speakerId,
            DateTimeOffset.UtcNow,
            "Jane",
            "Doe",
            "Speaker bio",
            "Other AG",
            null,
            ["https://social.example.com/jane"]
        );

        // Act
        var afterCreate = SpeakerAggregate.LoadFromHistory([created]);
        var afterUpdate = SpeakerAggregate.LoadFromHistory([created, updated]);

        // Assert
        Assert.Equal("Example GmbH", afterCreate.Company?.Value);
        Assert.Equal("https://example.com", afterCreate.Links.Website?.Value);
        Assert.Equal("https://blog.example.com", Assert.Single(afterCreate.Links.Additional).Value);
        Assert.Equal("Other AG", afterUpdate.Company?.Value);
        Assert.Null(afterUpdate.Links.Website);
        Assert.Equal(
            "https://social.example.com/jane",
            Assert.Single(afterUpdate.Links.Additional).Value
        );
    }

    [Fact]
    public void LoadFromHistory_ProfileFromBeforeCompanyAndLinksExisted_HasNone()
    {
        // Arrange
        var events = new List<IDomainEvent>
        {
            new SpeakerProfileCreatedEvent(
                GuidV7.NewGuid(),
                DateTimeOffset.UtcNow,
                GuidV7.NewGuid(),
                "Jane",
                "Doe",
                "Speaker bio"
            ),
        };

        // Act
        var speaker = SpeakerAggregate.LoadFromHistory(events);

        // Assert
        Assert.Null(speaker.Company);
        Assert.Null(speaker.Links.Website);
        Assert.Empty(speaker.Links.Additional);
    }

    [Fact]
    public void LoadFromHistory_ReplaysEventsAndCountsVersion()
    {
        // Arrange
        var speakerId = GuidV7.NewGuid();
        var userId = GuidV7.NewGuid();
        var events = new List<IDomainEvent>
        {
            new SpeakerProfileCreatedEvent(
                speakerId,
                DateTimeOffset.UtcNow,
                userId,
                "Jane",
                "Doe",
                "Speaker bio"
            ),
            new SpeakerProfileUpdatedEvent(
                speakerId,
                DateTimeOffset.UtcNow,
                "John",
                "Smith",
                "Updated bio"
            ),
        };

        // Act
        var speaker = SpeakerAggregate.LoadFromHistory(events);

        // Assert
        Assert.Equal(new SpeakerId(speakerId), speaker.Id);
        Assert.Equal(new UserId(userId), speaker.UserId);
        Assert.Equal(new Name("John", "Smith"), speaker.Name);
        Assert.Equal(new SpeakerBiography("Updated bio"), speaker.Biography);
        Assert.Equal(1, speaker.Version);
        Assert.Empty(speaker.GetUncommittedEvents());
    }

    [Fact]
    public void LoadFromHistory_UnknownEvent_IsIgnored()
    {
        // Arrange
        var speakerId = GuidV7.NewGuid();
        var events = new List<IDomainEvent>
        {
            new SpeakerProfileCreatedEvent(
                speakerId,
                DateTimeOffset.UtcNow,
                GuidV7.NewGuid(),
                "Jane",
                "Doe",
                "Speaker bio"
            ),
            new UnknownEvent(speakerId, DateTimeOffset.UtcNow),
        };

        // Act
        var speaker = SpeakerAggregate.LoadFromHistory(events);

        // Assert
        Assert.Equal(new Name("Jane", "Doe"), speaker.Name);
    }

    private static SpeakerAggregate CreateSpeaker() =>
        SpeakerAggregate.Create(
            new SpeakerId(GuidV7.NewGuid()),
            new UserId(GuidV7.NewGuid()),
            new Name("Jane", "Doe"),
            new SpeakerBiography("Speaker bio")
        );

    private record UnknownEvent(Guid AggregateId, DateTimeOffset OccurredAt) : IDomainEvent;
}
