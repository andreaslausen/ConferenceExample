using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ConferenceManagement.Events;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.TimeSlotManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Domain.UnitTests;

/// <summary>
/// Name, dates, venue and the call details stay correctable after the call for speakers was opened
/// or closed, until the program is published. Moving the dates must not leave a time slot or a
/// scheduled talk outside them, and a conference that left the draft keeps its dates and address.
/// </summary>
public class ConferenceCorrectionTests
{
    private static readonly DateTimeOffset Today = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset May18 = new(2027, 5, 18, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset May19 = new(2027, 5, 19, 0, 0, 0, TimeSpan.Zero);

    private static readonly Location Venue = new(
        new Text("Test Venue"),
        new Address("123 Main St", "Springfield", "IL", "62701", "US")
    );

    // --- Renaming ---------------------------------------------------------------------------

    [Theory]
    [InlineData(ConferenceStatus.Draft)]
    [InlineData(ConferenceStatus.CallForSpeakers)]
    [InlineData(ConferenceStatus.CallForSpeakersClosed)]
    public void Rename_UntilTheProgramIsPublished_Succeeds(ConferenceStatus status)
    {
        var conference = CreateConference(status);

        conference.Rename(new Text("Better Name"));

        Assert.Equal("Better Name", conference.Name.Value);
        var renamed = Assert.IsType<ConferenceRenamedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal("Better Name", renamed.Name);
    }

    [Fact]
    public void Rename_AfterTheProgramWasPublished_ThrowsDomainException()
    {
        var conference = CreateConference(ConferenceStatus.ProgramPublished);

        var exception = Assert.Throws<DomainException>(() =>
            conference.Rename(new Text("Better Name"))
        );

        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains("ProgramPublished", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal("Test Conference", conference.Name.Value);
    }

    // --- Details ----------------------------------------------------------------------------

    [Theory]
    [InlineData(ConferenceStatus.Draft)]
    [InlineData(ConferenceStatus.CallForSpeakers)]
    [InlineData(ConferenceStatus.CallForSpeakersClosed)]
    public void UpdateDetails_UntilTheProgramIsPublished_ReplacesEverything(ConferenceStatus status)
    {
        var conference = CreateConference(status);
        var newDays = new Time(May18.AddDays(30), May19.AddDays(31));
        var newVenue = new Location(
            new Text("New Venue"),
            new Address("1 New St", "Berlin", "BE", "10115", "DE")
        );
        var deadline = May18.AddDays(20);

        conference.UpdateDetails(
            new Text("New Name"),
            newDays,
            newVenue,
            Today,
            new Text("New description"),
            new Website("https://example.com"),
            new Text("New notes"),
            deadline
        );

        Assert.Equal("New Name", conference.Name.Value);
        Assert.Equal(newDays, conference.ConferenceTime);
        Assert.Equal(newVenue, conference.Location);
        Assert.Equal("New description", conference.Description?.Value);
        Assert.Equal("https://example.com", conference.Website?.Value);
        Assert.Equal("New notes", conference.SpeakerNotes?.Value);
        Assert.Equal(deadline, conference.SubmissionDeadline);
        var updated = Assert.IsType<ConferenceDetailsUpdatedEvent>(
            Assert.Single(conference.GetUncommittedEvents())
        );
        Assert.Equal("New Name", updated.Name);
        Assert.Equal(newDays.Start, updated.Start);
        Assert.Equal("Berlin", updated.City);
        Assert.Equal(deadline, updated.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_AfterTheProgramWasPublished_ThrowsDomainException()
    {
        var conference = CreateConference(ConferenceStatus.ProgramPublished);

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(
                new Text("New Name"),
                conference.ConferenceTime,
                conference.Location,
                Today
            )
        );

        Assert.Contains("cannot be edited", exception.Message);
        Assert.Contains("ProgramPublished", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal("Test Conference", conference.Name.Value);
    }

    [Theory]
    [InlineData(ConferenceStatus.CallForSpeakers)]
    [InlineData(ConferenceStatus.CallForSpeakersClosed)]
    public void UpdateDetails_AfterTheCallWasOpened_StillJudgesStartAndDeadlineWhenTheyChange(
        ConferenceStatus status
    )
    {
        var conference = CreateConference(status);
        var yesterday = new Time(Today.AddDays(-1), Today.AddDays(1));

        var startException = Assert.Throws<ArgumentException>(() =>
            conference.UpdateDetails(new Text("Name"), yesterday, Venue, Today)
        );
        var deadlineException = Assert.Throws<ArgumentException>(() =>
            conference.UpdateDetails(
                new Text("Name"),
                conference.ConferenceTime,
                Venue,
                Today,
                submissionDeadline: Today.AddHours(-1)
            )
        );

        Assert.Equal("conferenceTime", startException.ParamName);
        Assert.Equal("submissionDeadline", deadlineException.ParamName);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    // --- Dates and address stay complete -----------------------------------------------------

    public static TheoryData<ConferenceStatus, string> RemovedDetails()
    {
        var data = new TheoryData<ConferenceStatus, string>();
        foreach (
            var status in new[]
            {
                ConferenceStatus.CallForSpeakers,
                ConferenceStatus.CallForSpeakersClosed,
            }
        )
        {
            foreach (
                var removed in new[]
                {
                    "time",
                    "locationName",
                    "street",
                    "city",
                    "state",
                    "postalCode",
                    "country",
                }
            )
            {
                data.Add(status, removed);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(RemovedDetails))]
    public void UpdateDetails_RemovingDatesOrAddressAfterTheCallWasOpened_ThrowsDomainException(
        ConferenceStatus status,
        string removed
    )
    {
        var conference = CreateConference(status);
        var time = removed == "time" ? null : conference.ConferenceTime;
        var location = new Location(
            removed == "locationName" ? null : new Text("Test Venue"),
            new Address(
                removed == "street" ? null : "123 Main St",
                removed == "city" ? null : "Springfield",
                removed == "state" ? null : "IL",
                removed == "postalCode" ? null : "62701",
                removed == "country" ? null : "US"
            )
        );

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(new Text("Name"), time, location, Today)
        );

        Assert.Contains("cannot be removed", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(May18, conference.ConferenceTime?.Start);
        Assert.Equal(Venue, conference.Location);
    }

    [Fact]
    public void UpdateDetails_RemovingDatesWhileDraft_Succeeds()
    {
        var conference = CreateConference(ConferenceStatus.Draft);

        conference.UpdateDetails(
            new Text("Name"),
            null,
            new Location(null, new Address(null, null, null, null, null)),
            Today
        );

        Assert.Null(conference.ConferenceTime);
        Assert.Null(conference.Location.Name);
    }

    [Fact]
    public void UpdateDetails_CompletingDetailsOfAConferenceThatLeftTheDraftIncomplete_Succeeds()
    {
        // A conference that opened its call before dates and address were mandatory.
        var conference = ConferenceAggregate.LoadFromHistory([
            new ConferenceCreatedEvent(
                GuidV7.NewGuid(),
                Today,
                "Legacy Conference",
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
        ]);

        conference.UpdateDetails(
            new Text("Legacy Conference"),
            new Time(May18, May19),
            Venue,
            Today
        );

        Assert.Equal(May18, conference.ConferenceTime?.Start);
        Assert.Equal(Venue, conference.Location);
    }

    [Fact]
    public void UpdateDetails_ChangingDatesAndAddressAfterTheCallWasOpened_KeepsThemComplete()
    {
        var conference = CreateConference(ConferenceStatus.CallForSpeakers);
        var newVenue = new Location(
            new Text("Other Venue"),
            new Address("2 Other St", "Hamburg", "HH", "20095", "DE")
        );

        conference.UpdateDetails(
            new Text("Test Conference"),
            new Time(May18.AddDays(1), May19.AddDays(2)),
            newVenue,
            Today
        );

        Assert.Equal(newVenue, conference.Location);
        Assert.Equal(May18.AddDays(1), conference.ConferenceTime?.Start);
    }

    // --- Moving the dates with planned time slots and talks ----------------------------------

    [Fact]
    public void UpdateDetails_MovingTheDatesAwayFromATimeSlot_ThrowsDomainException()
    {
        var conference = CreateConferenceWithTimeSlotOnMay18();

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(
                new Text("Name"),
                new Time(May18.AddDays(1), May19.AddDays(1)),
                Venue,
                Today
            )
        );

        Assert.Contains("time slots or scheduled talks lie outside", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
        Assert.Equal(May18, conference.ConferenceTime?.Start);
    }

    [Fact]
    public void UpdateDetails_MovingTheDatesAwayFromAScheduledTalk_ThrowsDomainException()
    {
        var conference = CreateConferenceWithScheduledTalkOnMay18();

        var exception = Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(
                new Text("Name"),
                new Time(May18.AddDays(1), May19.AddDays(1)),
                Venue,
                Today
            )
        );

        Assert.Contains("time slots or scheduled talks lie outside", exception.Message);
        Assert.Empty(conference.GetUncommittedEvents());
    }

    [Fact]
    public void UpdateDetails_MovingTheDatesBeforeATimeSlot_ThrowsDomainException()
    {
        var conference = CreateConferenceWithTimeSlotOnMay18();

        Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(
                new Text("Name"),
                new Time(May18.AddDays(-2), May18.AddDays(-1)),
                Venue,
                Today
            )
        );
    }

    [Fact]
    public void UpdateDetails_ShorteningTheDatesAwayFromTheDayOfATimeSlot_ThrowsDomainException()
    {
        var conference = CreateConference(ConferenceStatus.CallForSpeakers);
        conference.AddTimeSlot(
            new TimeSlotId(GuidV7.NewGuid()),
            new Time(May19.AddHours(9), May19.AddHours(10))
        );

        Assert.Throws<DomainException>(() =>
            conference.UpdateDetails(new Text("Name"), new Time(May18, May18), Venue, Today)
        );
    }

    [Fact]
    public void UpdateDetails_RemovingTheDatesOfAConferenceWithATimeSlot_ThrowsDomainException()
    {
        var withoutDates = CreateConference(ConferenceStatus.Draft);
        withoutDates.AddTimeSlot(
            new TimeSlotId(GuidV7.NewGuid()),
            new Time(May18.AddHours(9), May18.AddHours(10))
        );

        var exception = Assert.Throws<DomainException>(() =>
            withoutDates.UpdateDetails(
                new Text("Name"),
                null,
                new Location(null, new Address(null, null, null, null, null)),
                Today
            )
        );

        Assert.Contains("time slots or scheduled talks lie outside", exception.Message);
        Assert.NotNull(withoutDates.ConferenceTime);
    }

    [Fact]
    public void UpdateDetails_MovingTheDatesWhileTheSlotsStayOnTheirDays_Succeeds()
    {
        // One slot on the first and one on the last of the new days.
        var conference = CreateConference(ConferenceStatus.CallForSpeakers);
        conference.AddTimeSlot(
            new TimeSlotId(GuidV7.NewGuid()),
            new Time(May18.AddHours(9), May18.AddHours(10))
        );
        conference.AddTimeSlot(
            new TimeSlotId(GuidV7.NewGuid()),
            new Time(May19.AddHours(9), May19.AddHours(10))
        );
        var newDays = new Time(May18.AddHours(8), May19.AddHours(18));

        conference.UpdateDetails(new Text("Name"), newDays, Venue, Today);

        Assert.Equal(newDays, conference.ConferenceTime);
    }

    [Fact]
    public void UpdateDetails_GivingTheConferenceMoreDays_KeepsTheScheduledTalkAndSlots()
    {
        var conference = CreateConferenceWithScheduledTalkOnMay18();
        var newDays = new Time(May18.AddDays(-1), May19.AddDays(1));

        conference.UpdateDetails(new Text("Name"), newDays, Venue, Today);

        Assert.Equal(newDays, conference.ConferenceTime);
        Assert.NotNull(Assert.Single(conference.Talks).Slot);
    }

    [Fact]
    public void UpdateDetails_MovingTheDatesWhileATalkIsNotScheduled_Succeeds()
    {
        var conference = CreateConference(ConferenceStatus.Draft);
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        conference.SubmitTalk(
            new TalkId(GuidV7.NewGuid()),
            talkTypeId,
            Today,
            new SubmissionVersion(1)
        );
        conference.ClearUncommittedEvents();
        var newDays = new Time(May18.AddDays(10), May19.AddDays(10));

        conference.UpdateDetails(new Text("Name"), newDays, Venue, Today);

        Assert.Equal(newDays, conference.ConferenceTime);
    }

    [Fact]
    public void UpdateDetails_KeepingTheDatesOfAConferenceWhoseSlotsLieOutsideThem_Succeeds()
    {
        // Dates could be moved away from the time slots while the conference was a draft, before
        // this was refused: such a conference can still be corrected as long as its dates stay.
        var created = new ConferenceCreatedEvent(
            GuidV7.NewGuid(),
            Today,
            "Legacy Conference",
            May18,
            May19,
            "Test Venue",
            "123 Main St",
            "Springfield",
            "IL",
            "62701",
            "US",
            GuidV7.NewGuid(),
            nameof(ConferenceStatus.CallForSpeakers)
        );
        var conference = ConferenceAggregate.LoadFromHistory([
            created,
            new ConferenceDetailsUpdatedEvent(
                created.AggregateId,
                Today,
                "Legacy Conference",
                May18.AddDays(30),
                May19.AddDays(30),
                "Test Venue",
                "123 Main St",
                "Springfield",
                "IL",
                "62701",
                "US"
            ),
            new TimeSlotAddedEvent(
                created.AggregateId,
                Today,
                GuidV7.NewGuid(),
                May18.AddHours(9),
                May18.AddHours(10)
            ),
        ]);

        conference.UpdateDetails(
            new Text("Corrected Name"),
            conference.ConferenceTime,
            Venue,
            Today
        );

        Assert.Equal("Corrected Name", conference.Name.Value);
    }

    // --- Helpers ----------------------------------------------------------------------------

    private static ConferenceAggregate CreateConference(ConferenceStatus status) =>
        ConferenceAggregate.LoadFromHistory([
            new ConferenceCreatedEvent(
                GuidV7.NewGuid(),
                Today,
                "Test Conference",
                May18,
                May19,
                "Test Venue",
                "123 Main St",
                "Springfield",
                "IL",
                "62701",
                "US",
                GuidV7.NewGuid(),
                status.ToString()
            ),
        ]);

    private static ConferenceAggregate CreateConferenceWithTimeSlotOnMay18()
    {
        var conference = CreateConference(ConferenceStatus.CallForSpeakers);
        conference.AddTimeSlot(
            new TimeSlotId(GuidV7.NewGuid()),
            new Time(May18.AddHours(9), May18.AddHours(10))
        );
        conference.ClearUncommittedEvents();
        return conference;
    }

    private static ConferenceAggregate CreateConferenceWithScheduledTalkOnMay18()
    {
        var conference = CreateConference(ConferenceStatus.Draft);
        var talkTypeId = new TalkTypeId(GuidV7.NewGuid());
        conference.DefineTalkType(talkTypeId, new Text("Talk"), 45);
        conference.ChangeStatus(ConferenceStatus.CallForSpeakers);
        var talkId = new TalkId(GuidV7.NewGuid());
        conference.SubmitTalk(talkId, talkTypeId, Today, new SubmissionVersion(1));
        conference.AcceptTalk(talkId);
        conference.ScheduleTalk(talkId, new Time(May18.AddHours(9), May18.AddHours(10)));
        conference.ClearUncommittedEvents();
        return conference;
    }
}
