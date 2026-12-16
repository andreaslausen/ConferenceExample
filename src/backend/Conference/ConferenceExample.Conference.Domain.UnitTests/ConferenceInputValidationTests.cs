using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.ValueObjects;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceAggregate = ConferenceExample.Conference.Domain.ConferenceManagement.Conference;

namespace ConferenceExample.Conference.Domain.UnitTests;

/// <summary>
/// Dates and deadline of a conference must make sense (not in the past, deadline before the
/// start), and a talk type has a realistic duration.
/// </summary>
public class ConferenceInputValidationTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 15, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Today = new(2027, 1, 10, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Yesterday = Today.AddDays(-1);

    private static readonly DateTimeOffset LaterThisYear = new(2027, 5, 18, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_StartingInTheFuture_Succeeds()
    {
        var conference = Create(Period(LaterThisYear));

        Assert.Equal(LaterThisYear, conference.ConferenceTime?.Start);
    }

    [Fact]
    public void Create_StartingTodayAtMidnight_Succeeds()
    {
        // The start of a conference is a calendar day: today counts, although midnight is gone.
        var conference = Create(Period(Today));

        Assert.Equal(Today, conference.ConferenceTime?.Start);
    }

    [Fact]
    public void Create_StartingYesterdayLate_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Create(Period(Today.AddSeconds(-1)))
        );

        Assert.Equal("conferenceTime", exception.ParamName);
        Assert.Contains("must not start in the past", exception.Message);
    }

    [Fact]
    public void Create_StartingLastYear_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Create(Period(Yesterday.AddYears(-1))));
    }

    [Fact]
    public void Create_WithoutDates_Succeeds()
    {
        var conference = Create(null);

        Assert.Null(conference.ConferenceTime);
    }

    [Fact]
    public void Create_WithDeadlineNowOrLater_Succeeds()
    {
        var atNow = Create(Period(LaterThisYear), deadline: Now);
        var later = Create(Period(LaterThisYear), deadline: Now.AddDays(3));

        Assert.Equal(Now, atNow.SubmissionDeadline);
        Assert.Equal(Now.AddDays(3), later.SubmissionDeadline);
    }

    [Fact]
    public void Create_WithDeadlineInThePast_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Create(Period(LaterThisYear), deadline: Now.AddTicks(-1))
        );

        Assert.Equal("submissionDeadline", exception.ParamName);
        Assert.Contains("must not be in the past", exception.Message);
    }

    [Fact]
    public void Create_WithDeadlineInThePastAndNoDates_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Create(null, deadline: Now.AddHours(-1)));
    }

    [Fact]
    public void Create_WithDeadlineAtTheStart_Succeeds()
    {
        var conference = Create(Period(LaterThisYear), deadline: LaterThisYear);

        Assert.Equal(LaterThisYear, conference.SubmissionDeadline);
    }

    [Fact]
    public void Create_WithDeadlineAfterTheStart_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Create(Period(LaterThisYear), deadline: LaterThisYear.AddTicks(1))
        );

        Assert.Equal("submissionDeadline", exception.ParamName);
        Assert.Contains("must not be after the start", exception.Message);
    }

    [Fact]
    public void Create_WithDeadlineAndNoDates_Succeeds()
    {
        var conference = Create(null, deadline: Now.AddYears(5));

        Assert.NotNull(conference.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_MovingTheStartToThePast_ThrowsArgumentException()
    {
        var conference = Create(Period(LaterThisYear));

        var exception = Assert.Throws<ArgumentException>(() =>
            Update(conference, Period(Yesterday))
        );

        Assert.Equal("conferenceTime", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_MovingTheStartToTodayOrLater_Succeeds()
    {
        var conference = Create(Period(LaterThisYear));

        Update(conference, Period(Today));

        Assert.Equal(Today, conference.ConferenceTime?.Start);
    }

    [Fact]
    public void UpdateDetails_KeepingAStartThatHasPassedSince_Succeeds()
    {
        // The conference was created in time; days later its other details can still be corrected.
        var conference = Create(Period(Today));

        Update(conference, Period(Today), now: Today.AddDays(30), name: "Renamed");

        Assert.Equal("Renamed", conference.Name.Value);
        Assert.Equal(Today, conference.ConferenceTime?.Start);
    }

    [Fact]
    public void UpdateDetails_ChangingOnlyTheEndOfAStartThatHasPassed_ThrowsArgumentException()
    {
        var conference = Create(Period(Today));

        Assert.Throws<ArgumentException>(() =>
            Update(conference, new Time(Today, Today.AddDays(5)), now: Today.AddDays(30))
        );
    }

    [Fact]
    public void UpdateDetails_RemovingTheDates_Succeeds()
    {
        var conference = Create(Period(Today));

        Update(conference, null, now: Today.AddDays(30));

        Assert.Null(conference.ConferenceTime);
    }

    [Fact]
    public void UpdateDetails_MovingTheDeadlineToThePast_ThrowsArgumentException()
    {
        var conference = Create(Period(LaterThisYear), deadline: Now.AddDays(10));

        var exception = Assert.Throws<ArgumentException>(() =>
            Update(conference, Period(LaterThisYear), deadline: Now.AddTicks(-1))
        );

        Assert.Equal("submissionDeadline", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_SettingADeadlineInThePastWhereThereWasNone_ThrowsArgumentException()
    {
        var conference = Create(Period(LaterThisYear));

        Assert.Throws<ArgumentException>(() =>
            Update(conference, Period(LaterThisYear), deadline: Now.AddDays(-1))
        );
    }

    [Fact]
    public void UpdateDetails_KeepingADeadlineThatHasPassedSince_Succeeds()
    {
        var deadline = Now.AddDays(10);
        var conference = Create(Period(LaterThisYear), deadline: deadline);

        Update(
            conference,
            Period(LaterThisYear),
            now: deadline.AddDays(1),
            deadline: deadline,
            name: "Renamed"
        );

        Assert.Equal("Renamed", conference.Name.Value);
        Assert.Equal(deadline, conference.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_RemovingADeadlineThatHasPassed_Succeeds()
    {
        var conference = Create(Period(LaterThisYear), deadline: Now.AddDays(10));

        Update(conference, Period(LaterThisYear), now: Now.AddDays(11));

        Assert.Null(conference.SubmissionDeadline);
    }

    [Fact]
    public void UpdateDetails_DeadlineAfterTheStart_ThrowsArgumentException()
    {
        var conference = Create(Period(LaterThisYear));

        var exception = Assert.Throws<ArgumentException>(() =>
            Update(conference, Period(LaterThisYear), deadline: LaterThisYear.AddTicks(1))
        );

        Assert.Equal("submissionDeadline", exception.ParamName);
        Assert.Contains("must not be after the start", exception.Message);
    }

    [Fact]
    public void UpdateDetails_MovingTheStartBeforeAnUnchangedDeadline_ThrowsArgumentException()
    {
        var deadline = Now.AddDays(100);
        var conference = Create(Period(LaterThisYear), deadline: deadline);

        Assert.Throws<ArgumentException>(() =>
            Update(conference, Period(deadline.AddDays(-1)), deadline: deadline)
        );
    }

    [Fact]
    public void UpdateDetails_DeadlineAtTheStart_Succeeds()
    {
        var conference = Create(Period(LaterThisYear));

        Update(conference, Period(LaterThisYear), deadline: LaterThisYear);

        Assert.Equal(LaterThisYear, conference.SubmissionDeadline);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(45)]
    [InlineData(720)]
    public void DefineTalkType_WithARealisticDuration_Succeeds(int minutes)
    {
        var conference = Create(null);

        conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), minutes);

        Assert.Equal(minutes, Assert.Single(conference.TalkTypes).DurationInMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(721)]
    [InlineData(100000)]
    public void DefineTalkType_WithAnUnrealisticDuration_ThrowsArgumentException(int minutes)
    {
        var conference = Create(null);

        var exception = Assert.Throws<ArgumentException>(() =>
            conference.DefineTalkType(new TalkTypeId(GuidV7.NewGuid()), new Text("Talk"), minutes)
        );

        Assert.Equal("durationInMinutes", exception.ParamName);
        Assert.Contains("between 1 and 720 minutes", exception.Message);
        Assert.Empty(conference.TalkTypes);
    }

    [Fact]
    public void DefineTalkType_TheLimitsAreOneMinuteAndTwelveHours()
    {
        Assert.Equal(1, TalkType.MinDurationInMinutes);
        Assert.Equal(720, TalkType.MaxDurationInMinutes);
    }

    private static Time Period(DateTimeOffset start) => new(start, start.AddDays(1));

    private static ConferenceAggregate Create(Time? time, DateTimeOffset? deadline = null) =>
        ConferenceAggregate.Create(
            new ConferenceId(GuidV7.NewGuid()),
            new Text("Test Conference"),
            time,
            new Location(null, new Address(null, null, null, null, null)),
            new OrganizerId(GuidV7.NewGuid()),
            Now,
            submissionDeadline: deadline
        );

    private static void Update(
        ConferenceAggregate conference,
        Time? time,
        DateTimeOffset? now = null,
        DateTimeOffset? deadline = null,
        string name = "Test Conference"
    ) =>
        conference.UpdateDetails(
            new Text(name),
            time,
            new Location(null, new Address(null, null, null, null, null)),
            now ?? Now,
            submissionDeadline: deadline
        );
}
