using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.AssignTalkToRoom;
using ConferenceExample.Conference.Application.ChangeConferenceStatus;
using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Application.GetConferenceRooms;
using ConferenceExample.Conference.Application.GetConferenceSchedule;
using ConferenceExample.Conference.Application.ScheduleTalk;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using Microsoft.AspNetCore.Mvc;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// Accepting and scheduling a submitted talk, and the public program that results from it. The
/// program is read anonymously, as a visitor would.
/// </summary>
[Binding]
public class ConferenceProgramSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the organizer accepts the talk and schedules it in the room {string}")]
    public async Task WhenTheOrganizerAcceptsAndSchedulesTheTalk(string roomName)
    {
        state.SignInAsOrganizer();
        var conference = $"/api/conferences/{state.ConferenceId}";

        var rooms = await httpClient.GetFromJsonAsync<List<GetConferenceRoomsDto>>(
            $"{conference}/rooms",
            ResponseJsonOptions
        );
        var room = Assert.Single(rooms!, r => r.Name == roomName);

        var accepted = await httpClient.PutAsync($"{conference}/talks/{state.TalkId}/accept", null);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);

        // The first of the two days the test conference takes place on.
        var start = new DateTimeOffset(2027, 5, 18, 9, 0, 0, TimeSpan.Zero);
        var scheduled = await httpClient.PutAsJsonAsync(
            $"{conference}/talks/{state.TalkId}/schedule",
            new ScheduleTalkDto { Start = start, End = start.AddMinutes(30) }
        );
        Assert.Equal(HttpStatusCode.NoContent, scheduled.StatusCode);

        var assigned = await httpClient.PutAsJsonAsync(
            $"{conference}/talks/{state.TalkId}/room",
            new AssignTalkToRoomDto { RoomId = room.Id }
        );
        Assert.Equal(HttpStatusCode.NoContent, assigned.StatusCode);
    }

    [When("the organizer publishes the program")]
    public async Task WhenTheOrganizerPublishesTheProgram()
    {
        state.SignInAsOrganizer();
        var response = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.ProgramPublished }
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When("the organizer tries to accept the talk")]
    public async Task WhenTheOrganizerTriesToAcceptTheTalk()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/accept",
            null
        );
    }

    [When("the organizer tries to reject the talk")]
    public async Task WhenTheOrganizerTriesToRejectTheTalk()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/reject",
            null
        );
    }

    [Then("the conference request is refused because the program has been published")]
    public Task ThenTheRequestIsRefusedBecauseTheProgramHasBeenPublished() =>
        AssertRefusalMentions("program has been published");

    [Then("the conference request is refused because the room is used by scheduled talks")]
    public Task ThenTheRequestIsRefusedBecauseTheRoomIsUsed() =>
        AssertRefusalMentions("used by scheduled talks");

    [Then("the conference schedule eventually shows the talk {string} as {word}")]
    public async Task ThenTheScheduleEventuallyShowsTheTalkAs(string title, string status)
    {
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var schedule = await httpClient.GetFromJsonAsync<List<GetConferenceScheduleDto>>(
                    $"/api/conferences/{state.ConferenceId}/schedule",
                    ResponseJsonOptions
                );
                return schedule?.FirstOrDefault(s => s.Title == title && s.Status == status);
            },
            $"GET /api/conferences/{state.ConferenceId}/schedule listing {title} as {status}"
        );
    }

    [Then("the public program is empty although the talk {string} is scheduled")]
    public async Task ThenTheProgramIsEmptyAlthoughTheTalkIsScheduled(string title)
    {
        // The organizer's schedule comes from the same projection as the program: once it lists
        // the talk in its room, an empty program cannot be explained by projection lag.
        state.SignInAsOrganizer();
        await Eventually.Succeeds(
            async () =>
            {
                var schedule = await httpClient.GetFromJsonAsync<List<GetConferenceScheduleDto>>(
                    $"/api/conferences/{state.ConferenceId}/schedule",
                    ResponseJsonOptions
                );
                return schedule?.FirstOrDefault(s => s.Title == title && s.RoomName is not null);
            },
            $"GET /api/conferences/{state.ConferenceId}/schedule listing {title} in a room"
        );

        Assert.Empty(await GetPublicProgram());
    }

    [Then("the public program does not list the talk {string}")]
    public async Task ThenTheProgramDoesNotListTheTalk(string title) =>
        Assert.DoesNotContain(await GetPublicProgram(), e => e.TalkTitle == title);

    [Then("the public program lists the talk {string} by {string} with the co-speakers {string}")]
    public async Task ThenTheProgramListsTheTalkWithCoSpeakers(
        string title,
        string speaker,
        string coSpeakers
    )
    {
        var entry = await WaitForProgramEntry(title);

        Assert.Equal(speaker, entry.SpeakerName);
        Assert.Equal(coSpeakers.Split(", "), entry.CoSpeakerNames);
    }

    [Then(
        "the public program shows the talk {string} of type {string} with abstract {string} and the tags {string}"
    )]
    public async Task ThenTheProgramShowsTheTalkDetails(
        string title,
        string talkType,
        string @abstract,
        string tags
    )
    {
        var entry = await WaitForProgramEntry(title);

        Assert.Equal(talkType, entry.TalkTypeName);
        Assert.Equal(@abstract, entry.Abstract);
        Assert.Equal(tags.Split(", "), entry.Tags);
    }

    [Then("the public program lists the talk {string} by {string} without co-speakers")]
    public async Task ThenTheProgramListsTheTalkWithoutCoSpeakers(string title, string speaker)
    {
        var entry = await WaitForProgramEntry(title);

        Assert.Equal(speaker, entry.SpeakerName);
        Assert.Empty(entry.CoSpeakerNames);
    }

    private async Task AssertRefusalMentions(string reason)
    {
        // The reason a client gets to see is the ProblemDetails' detail.
        var problem = await state.LastResponse.Content.ReadFromJsonAsync<ProblemDetails>(
            ResponseJsonOptions
        );
        Assert.NotNull(problem);
        Assert.Contains(reason, problem.Detail);
    }

    private async Task<List<GetConferenceProgramDto>> GetPublicProgram()
    {
        state.SignOut();
        var response = await httpClient.GetAsync($"/api/conferences/{state.ConferenceId}/program");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var program = await response.Content.ReadFromJsonAsync<List<GetConferenceProgramDto>>(
            ResponseJsonOptions
        );
        return Assert.IsType<List<GetConferenceProgramDto>>(program);
    }

    private async Task<GetConferenceProgramDto> WaitForProgramEntry(string title)
    {
        state.SignOut();

        return await Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/program"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var program = await response.Content.ReadFromJsonAsync<
                    List<GetConferenceProgramDto>
                >(ResponseJsonOptions);
                return program?.FirstOrDefault(e => e.TalkTitle == title && e.RoomName is not null);
            },
            $"GET /api/conferences/{state.ConferenceId}/program listing {title}"
        );
    }
}
