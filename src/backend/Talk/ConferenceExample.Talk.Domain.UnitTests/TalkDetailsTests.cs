namespace ConferenceExample.Talk.Domain.UnitTests;

using ConferenceExample.Talk.Domain.ConferenceManagement;
using ConferenceExample.Talk.Domain.SpeakerManagement;
using ConferenceExample.Talk.Domain.TalkManagement;
using ConferenceExample.Talk.Domain.TalkManagement.Events;
using ConferenceExample.Talk.Domain.ValueObjects.Ids;
using Xunit;
using TalkAggregate = ConferenceExample.Talk.Domain.TalkManagement.Talk;

public class TalkDetailsTests
{
    [Fact]
    public void None_StatesNothing()
    {
        Assert.Null(TalkDetails.None.Language);
        Assert.Null(TalkDetails.None.Level);
        Assert.Null(TalkDetails.None.Notes);
    }

    [Fact]
    public void FromOptional_Names_ParsesLanguageLevelAndNotes()
    {
        // Act
        var details = TalkDetails.FromOptional("English", "Expert", " Bring a flipchart. ");

        // Assert
        Assert.Equal(TalkLanguage.English, details.Language);
        Assert.Equal(TalkLevel.Expert, details.Level);
        Assert.Equal("Bring a flipchart.", details.Notes?.Value);
    }

    [Theory]
    [InlineData("German", TalkLanguage.German)]
    [InlineData("English", TalkLanguage.English)]
    public void FromOptional_EveryLanguage_IsKnown(string name, TalkLanguage expected)
    {
        Assert.Equal(expected, TalkDetails.FromOptional(name, null, null).Language);
    }

    [Theory]
    [InlineData("Beginner", TalkLevel.Beginner)]
    [InlineData("Intermediate", TalkLevel.Intermediate)]
    [InlineData("Expert", TalkLevel.Expert)]
    public void FromOptional_EveryLevel_IsKnown(string name, TalkLevel expected)
    {
        Assert.Equal(expected, TalkDetails.FromOptional(null, name, null).Level);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void FromOptional_MissingOrBlank_IsNotStated(string? value)
    {
        Assert.Equal(TalkDetails.None, TalkDetails.FromOptional(value, value, value));
    }

    [Theory]
    [InlineData("French")]
    [InlineData("german")]
    [InlineData("0")]
    [InlineData("1")]
    public void FromOptional_UnknownLanguage_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            TalkDetails.FromOptional(value, null, null)
        );
        Assert.Equal("language", exception.ParamName);
        Assert.Contains($"Unknown TalkLanguage '{value}'", exception.Message);
    }

    [Theory]
    [InlineData("Wizard")]
    [InlineData("expert")]
    [InlineData("0")]
    [InlineData("2")]
    public void FromOptional_UnknownLevel_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            TalkDetails.FromOptional(null, value, null)
        );
        Assert.Equal("level", exception.ParamName);
        Assert.Contains($"Unknown TalkLevel '{value}'", exception.Message);
    }

    [Fact]
    public void FromOptional_NotesTooLong_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            TalkDetails.FromOptional(null, null, new string('a', OrganizerNotes.MaxLength + 1))
        );
    }

    [Fact]
    public void Create_WithoutDetails_StatesNone_AndRaisesNoDetails()
    {
        // Act
        var talk = CreateTalk();

        // Assert
        Assert.Equal(TalkDetails.None, talk.Details);
        var created = Assert.IsType<TalkCreatedEvent>(Assert.Single(talk.GetUncommittedEvents()));
        Assert.Null(created.Language);
        Assert.Null(created.Level);
        Assert.Null(created.OrganizerNotes);
    }

    [Fact]
    public void Create_WithDetails_KeepsThemAndRaisesThemWithTheEvent()
    {
        // Act
        var talk = CreateTalk(TalkDetails.FromOptional("German", "Beginner", "Early slot please."));

        // Assert
        Assert.Equal(TalkLanguage.German, talk.Details.Language);
        Assert.Equal(TalkLevel.Beginner, talk.Details.Level);
        Assert.Equal("Early slot please.", talk.Details.Notes?.Value);
        var created = Assert.IsType<TalkCreatedEvent>(Assert.Single(talk.GetUncommittedEvents()));
        Assert.Equal("German", created.Language);
        Assert.Equal("Beginner", created.Level);
        Assert.Equal("Early slot please.", created.OrganizerNotes);
    }

    [Fact]
    public void EditDetails_ReplacesThemAsAWholeAndRaisesEvent()
    {
        // Arrange
        var talk = CreateTalk(TalkDetails.FromOptional("German", "Beginner", "Early slot please."));
        talk.ClearUncommittedEvents();

        // Act
        talk.EditDetails(TalkDetails.FromOptional("English", null, null));

        // Assert
        Assert.Equal(TalkLanguage.English, talk.Details.Language);
        Assert.Null(talk.Details.Level);
        Assert.Null(talk.Details.Notes);
        var edited = Assert.IsType<TalkDetailsEditedEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Equal(talk.Id.Value.Value, edited.AggregateId);
        Assert.Equal("English", edited.Language);
        Assert.Null(edited.Level);
        Assert.Null(edited.OrganizerNotes);
    }

    [Fact]
    public void EditDetails_CarriesLevelAndNotes()
    {
        // Arrange
        var talk = CreateTalk();
        talk.ClearUncommittedEvents();

        // Act
        talk.EditDetails(TalkDetails.FromOptional(null, "Intermediate", "Second day, please."));

        // Assert
        var edited = Assert.IsType<TalkDetailsEditedEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Null(edited.Language);
        Assert.Equal("Intermediate", edited.Level);
        Assert.Equal("Second day, please.", edited.OrganizerNotes);
    }

    [Fact]
    public void SubmitToConference_SnapshotsTheDetailsAtSubmissionTime()
    {
        // Arrange
        var talk = CreateTalk(TalkDetails.FromOptional("German", "Expert", "Needs a quiet room."));
        talk.ClearUncommittedEvents();

        // Act
        talk.SubmitToConference(
            new ConferenceId(GuidV7.NewGuid()),
            new TalkTypeId(GuidV7.NewGuid())
        );
        talk.EditDetails(TalkDetails.FromOptional("English", "Beginner", "Changed my mind."));

        // Assert
        var submitted = Assert.IsType<TalkSubmittedToConferenceEvent>(
            talk.GetUncommittedEvents().First()
        );
        Assert.Equal("German", submitted.Language);
        Assert.Equal("Expert", submitted.Level);
        Assert.Equal("Needs a quiet room.", submitted.OrganizerNotes);
    }

    [Fact]
    public void SubmitToConference_WithoutDetails_CarriesNone()
    {
        // Arrange
        var talk = CreateTalk();
        talk.ClearUncommittedEvents();

        // Act
        talk.SubmitToConference(
            new ConferenceId(GuidV7.NewGuid()),
            new TalkTypeId(GuidV7.NewGuid())
        );

        // Assert
        var submitted = Assert.IsType<TalkSubmittedToConferenceEvent>(
            Assert.Single(talk.GetUncommittedEvents())
        );
        Assert.Null(submitted.Language);
        Assert.Null(submitted.Level);
        Assert.Null(submitted.OrganizerNotes);
    }

    [Fact]
    public void LoadFromHistory_ReplaysTheDetails()
    {
        // Arrange
        var talkId = GuidV7.NewGuid();
        var events = new List<IDomainEvent>
        {
            new TalkCreatedEvent(
                talkId,
                DateTimeOffset.UtcNow,
                "Title",
                "Abstract",
                GuidV7.NewGuid(),
                [],
                "German",
                "Beginner",
                "First notes"
            ),
            new TalkDetailsEditedEvent(talkId, DateTimeOffset.UtcNow, "English", "Expert", "Later"),
        };

        // Act
        var created = TalkAggregate.LoadFromHistory(events.Take(1));
        var edited = TalkAggregate.LoadFromHistory(events);

        // Assert
        Assert.Equal(TalkLanguage.German, created.Details.Language);
        Assert.Equal(TalkLevel.Beginner, created.Details.Level);
        Assert.Equal("First notes", created.Details.Notes?.Value);
        Assert.Equal(TalkLanguage.English, edited.Details.Language);
        Assert.Equal(TalkLevel.Expert, edited.Details.Level);
        Assert.Equal("Later", edited.Details.Notes?.Value);
    }

    [Fact]
    public void LoadFromHistory_TalkCreatedBeforeTheDetailsExisted_HasNone()
    {
        // Arrange
        var talkId = GuidV7.NewGuid();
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
        };

        // Act
        var talk = TalkAggregate.LoadFromHistory(events);

        // Assert
        Assert.Equal(TalkDetails.None, talk.Details);
    }

    private static TalkAggregate CreateTalk(TalkDetails? details = null) =>
        TalkAggregate.Create(
            new TalkId(GuidV7.NewGuid()),
            new TalkTitle("Test Title"),
            new Abstract("Test Abstract"),
            [new TalkTag("Tag1")],
            new SpeakerId(GuidV7.NewGuid()),
            details
        );
}
