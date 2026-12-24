using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TalkManagement.Events;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Domain.UnitTests;

/// <summary>
/// Description, website, speaker notes and the submission deadline of a conference.
/// </summary>
public class ConferenceCallDetailsTests
{
    // The moment the fixtures are created and changed at: fixed, so they stay valid as time passes.
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset Deadline = new(2027, 3, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithoutCallDetails_LeavesThemEmpty()
    {
        // Act
        var conference = CreateConference();

        // Assert
        Assert.Null(conference.Description);
        Assert.Null(conference.Website);
        Assert.Null(conference.SpeakerNotes);
        Assert.Null(conference.SubmissionDeadline);
    }

    [Fact]
    public void Create_WithCallDetails_SetsThemAndRaisesThemInTheEvent()
    {
        // Act
        var conference = CreateConference(
            new Text("A conference about software"),
            new Website("https://example.com"),
            new Text("Please keep abstracts short"),
            Deadline
        );

        // Assert
        Assert.Equal("A conference about software", conference.Description?.Value);
        Assert.Equal("https://example.com", conference.Website?.Value);
        Assert.Equal("Please keep abstracts short", conference.SpeakerNotes?.Value);
        Assert.Equal(Deadline, conference.SubmissionDeadline);

        var created = Assert.IsType<ConferenceCreatedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal("A conference about software", created.Description);
        Assert.Equal("https://example.com", created.Website);
        Assert.Equal("Please keep abstracts short", created.SpeakerNotes);
        Assert.Equal(Deadline, created.SubmissionDeadline);
    }

    [Fact]
    public void LoadFromHistory_Created_RestoresCallDetails()
    {
        // Arrange
        var created = CreateConference(
                new Text("A conference about software"),
                new Website("https://example.com"),
                new Text("Please keep abstracts short"),
                Deadline
            )
            .GetUncommittedEvents();

        // Act
        var replayed = ConferenceAggregate.LoadFromHistory(created);

        // Assert
        Assert.Equal("A conference about software", replayed.Description?.Value);
        Assert.Equal("https://example.com", replayed.Website?.Value);
        Assert.Equal("Please keep abstracts short", replayed.SpeakerNotes?.Value);
        Assert.Equal(Deadline, replayed.SubmissionDeadline);
    }

    [Fact]
    public void LoadFromHistory_EventsWrittenBeforeTheCallDetailsExisted_LeaveThemEmpty()
    {
        // Arrange
        var id = Guid.CreateVersion7();
        var created = new ConferenceCreatedEvent(
            id,
            DateTimeOffset.UtcNow,
            "Conference",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            Guid.CreateVersion7(),
            nameof(ConferenceStatus.Draft)
        );
        var updated = new ConferenceDetailsUpdatedEvent(
            id,
            DateTimeOffset.UtcNow,
            "Conference",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null
        );

        // Act
        var replayed = ConferenceAggregate.LoadFromHistory([created, updated]);

        // Assert
        Assert.Null(replayed.Description);
        Assert.Null(replayed.Website);
        Assert.Null(replayed.SpeakerNotes);
        Assert.Null(replayed.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_WithCallDetails_ReplacesThemAndRaisesThemInTheEvent()
    {
        // Arrange
        var conference = CreateConference(
            new Text("Old description"),
            new Website("https://old.example.com"),
            new Text("Old notes"),
            Deadline.AddDays(-1)
        );
        conference.ClearUncommittedEvents();

        // Act
        conference.UpdateDetails(
            new Text("Test Conference"),
            null,
            EmptyLocation(),
            Today,
            new Text("New description"),
            new Website("https://new.example.com"),
            new Text("New notes"),
            Deadline
        );

        // Assert
        Assert.Equal("New description", conference.Description?.Value);
        Assert.Equal("https://new.example.com", conference.Website?.Value);
        Assert.Equal("New notes", conference.SpeakerNotes?.Value);
        Assert.Equal(Deadline, conference.SubmissionDeadline);

        var updated = Assert.IsType<ConferenceDetailsUpdatedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal("New description", updated.Description);
        Assert.Equal("https://new.example.com", updated.Website);
        Assert.Equal("New notes", updated.SpeakerNotes);
        Assert.Equal(Deadline, updated.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_WithoutCallDetails_RemovesThem()
    {
        // Arrange
        var conference = CreateConference(
            new Text("Description"),
            new Website("https://example.com"),
            new Text("Notes"),
            Deadline
        );

        // Act
        conference.UpdateDetails(new Text("Test Conference"), null, EmptyLocation(), Today);

        // Assert
        Assert.Null(conference.Description);
        Assert.Null(conference.Website);
        Assert.Null(conference.SpeakerNotes);
        Assert.Null(conference.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_AfterTheCallForSpeakersOpened_ThrowsDomainException()
    {
        // Arrange
        var conference = CreateOpenConference(null, out _);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(
                new Text("Test Conference"),
                null,
                EmptyLocation(),
                Today,
                new Text("Description")
            )
        );
    }

    [Fact]
    public void SubmitTalk_BeforeTheDeadline_RegistersTheSubmission()
    {
        // Arrange
        var conference = CreateOpenConference(Deadline, out var talkTypeId);
        conference.ClearUncommittedEvents();
        var talkId = new TalkId(GuidV7.NewGuid());

        // Act
        conference.SubmitTalk(
            talkId,
            talkTypeId,
            Deadline.AddMinutes(-1),
            new SubmissionVersion(1)
        );

        // Assert
        Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void SubmitTalk_AtTheDeadline_RegistersTheSubmission()
    {
        // Arrange
        var conference = CreateOpenConference(Deadline, out var talkTypeId);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            talkTypeId,
            Deadline,
            new SubmissionVersion(1)
        );

        // Assert
        Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void SubmitTalk_AfterTheDeadline_RaisesTalkSubmissionRejectedEvent()
    {
        // Arrange
        var conference = CreateOpenConference(Deadline, out var talkTypeId);
        conference.ClearUncommittedEvents();
        var talkId = new TalkId(GuidV7.NewGuid());

        // Act - the call for speakers is still open: only the organizer closes it.
        conference.SubmitTalk(talkId, talkTypeId, Deadline.AddTicks(1), new SubmissionVersion(1));

        // Assert
        var rejected = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(talkId.Value.Value, rejected.TalkId);
        Assert.Equal(
            nameof(SubmissionRejectionReason.SubmissionDeadlinePassed),
            rejected.ReasonCode
        );
        Assert.Equal($"The deadline for talk submissions ended at {Deadline:O}.", rejected.Reason);
        Assert.Empty(conference.Talks);
    }

    [Fact]
    public void SubmitTalk_WithoutADeadline_RegistersTheSubmissionAtAnyTime()
    {
        // Arrange
        var conference = CreateOpenConference(null, out var talkTypeId);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            talkTypeId,
            DateTimeOffset.MaxValue,
            new SubmissionVersion(1)
        );

        // Assert
        Assert.IsType<TalkSubmissionRegisteredEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
    }

    [Fact]
    public void SubmitTalk_AfterTheDeadlineButTheCallIsClosed_NamesTheClosedCall()
    {
        // Arrange
        var conference = CreateOpenConference(Deadline, out var talkTypeId);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakersClosed);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            talkTypeId,
            Deadline.AddDays(1),
            new SubmissionVersion(1)
        );

        // Assert
        var rejected = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(
            nameof(SubmissionRejectionReason.NotAcceptingSubmissions),
            rejected.ReasonCode
        );
    }

    [Fact]
    public void SubmitTalk_AfterTheDeadlineWithAnUnknownTalkType_NamesTheDeadline()
    {
        // Arrange
        var conference = CreateOpenConference(Deadline, out _);
        conference.ClearUncommittedEvents();

        // Act
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            new TalkTypeId(GuidV7.NewGuid()),
            Deadline.AddDays(1),
            new SubmissionVersion(1)
        );

        // Assert
        var rejected = Assert.IsType<TalkSubmissionRejectedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal(
            nameof(SubmissionRejectionReason.SubmissionDeadlinePassed),
            rejected.ReasonCode
        );
    }

    private static Location EmptyLocation() => new(null, new Address(null, null, null, null, null));

    private static ConferenceAggregate CreateConference(
        Text? description = null,
        Website? website = null,
        Text? speakerNotes = null,
        DateTimeOffset? submissionDeadline = null
    ) =>
        ConferenceAggregate.Create(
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
            Today,
            description,
            website,
            speakerNotes,
            submissionDeadline
        );

    private static ConferenceAggregate CreateOpenConference(
        DateTimeOffset? submissionDeadline,
        out TalkTypeId talkTypeId
    )
    {
        var conference = CreateConference(submissionDeadline: submissionDeadline);
        talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        return conference;
    }
}
