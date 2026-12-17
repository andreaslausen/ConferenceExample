using System.Net;
using System.Text;
using ConferenceExample.AcceptanceTests.Infrastructure;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// The public program as an iCalendar download, read anonymously as a visitor would. The calendar
/// is checked as the raw text a calendar application receives, not through the program DTOs.
/// </summary>
[Binding]
public class ConferenceProgramCalendarSteps(HttpClient httpClient, ScenarioState state)
{
    private string _calendar = string.Empty;

    [Then(
        "the public program calendar eventually has the event {string} in the room {string} from {string} to {string}"
    )]
    public async Task ThenTheCalendarEventuallyHasTheEvent(
        string title,
        string room,
        string start,
        string end
    )
    {
        state.SignOut();

        var calendar = await Eventually.Succeeds(
            async () =>
            {
                var response = await GetCalendar();
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var content = await response.Content.ReadAsStringAsync();
                return EventOf(content, title) is null ? null : content;
            },
            $"GET /api/conferences/{state.ConferenceId}/program.ics listing {title}"
        );
        _calendar = calendar;

        var properties = EventOf(calendar, title)!;
        Assert.Equal(room, Unescape(properties["LOCATION"]));
        Assert.Equal(start, properties["DTSTART"]);
        Assert.Equal(end, properties["DTEND"]);
    }

    [Then("the calendar event {string} is described by {string}")]
    public void ThenTheCalendarEventIsDescribedBy(string title, string description)
    {
        var properties = EventOf(_calendar, title);

        Assert.NotNull(properties);
        // The scenario writes a line break as \n.
        Assert.Equal(description.Replace("\\n", "\n"), Unescape(properties["DESCRIPTION"]));
    }

    [Then("the public program calendar has no line longer than 75 bytes")]
    public void ThenTheCalendarHasNoLongLines()
    {
        Assert.EndsWith("\r\n", _calendar);
        foreach (var line in _calendar.Split("\r\n"))
        {
            Assert.True(
                Encoding.UTF8.GetByteCount(line) <= 75,
                $"The calendar line is longer than 75 bytes: {line}"
            );
        }
    }

    [Then("the public program calendar does not list the talk {string}")]
    public void ThenTheCalendarDoesNotListTheTalk(string title) =>
        Assert.Null(EventOf(_calendar, title));

    [Then("the public program calendar is not available")]
    public async Task ThenTheCalendarIsNotAvailable()
    {
        state.SignOut();
        var response = await GetCalendar();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private Task<HttpResponseMessage> GetCalendar() =>
        httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/program.ics");

    /// <summary>The properties of the VEVENT with the given summary, or null when there is none.</summary>
    private static Dictionary<string, string>? EventOf(string calendar, string title)
    {
        // Folded lines continue on the next line after a space.
        var lines = calendar.Replace("\r\n ", string.Empty).Split("\r\n");

        Dictionary<string, string>? current = null;
        foreach (var line in lines)
        {
            if (line == "BEGIN:VEVENT")
                current = new Dictionary<string, string>();
            else if (line == "END:VEVENT")
            {
                if (current is not null && Unescape(current["SUMMARY"]) == title)
                    return current;
                current = null;
            }
            else if (current is not null)
            {
                var colon = line.IndexOf(':');
                current[line[..colon]] = line[(colon + 1)..];
            }
        }

        return null;
    }

    private static string Unescape(string text)
    {
        var result = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 1 < text.Length)
            {
                i++;
                result.Append(text[i] == 'n' ? '\n' : text[i]);
            }
            else
            {
                result.Append(text[i]);
            }
        }

        return result.ToString();
    }
}
