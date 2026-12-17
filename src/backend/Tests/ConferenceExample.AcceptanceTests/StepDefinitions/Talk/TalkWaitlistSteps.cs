using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.Conference.Application.ChangeConferenceStatus;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using Microsoft.AspNetCore.Mvc;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Talk;

/// <summary>
/// Putting a submission on the conference's waiting list, the third decision next to accepting and
/// rejecting. What the speaker and the organizer see of it is asserted with the steps of the other
/// decisions, which take the status as a word.
/// </summary>
[Binding]
public class TalkWaitlistSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("the organizer puts the talk on the waiting list")]
    public async Task WhenTheOrganizerPutsTheTalkOnTheWaitingList()
    {
        state.SignInAsOrganizer();
        var response = await httpClient.PutAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{state.TalkId}/waitlist",
            content: null
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [When("the organizer tries to put the talk on the waiting list")]
    public async Task WhenTheOrganizerTriesToPutTheTalkOnTheWaitingList()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await Waitlist(state.TalkId);
    }

    [When("the other organizer tries to put the talk on the waiting list")]
    public async Task WhenTheOtherOrganizerTriesToPutTheTalkOnTheWaitingList()
    {
        state.SignInAsOtherOrganizer();
        state.LastResponse = await Waitlist(state.TalkId);
    }

    [When("the speaker tries to put the talk on the waiting list")]
    public async Task WhenTheSpeakerTriesToPutTheTalkOnTheWaitingList()
    {
        state.SignInAsSpeaker();
        state.LastResponse = await Waitlist(state.TalkId);
    }

    [When(
        "the organizer tries to put a talk that is not part of the conference on the waiting list"
    )]
    public async Task WhenTheOrganizerTriesToPutAnUnknownTalkOnTheWaitingList()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await Waitlist(Guid.CreateVersion7());
    }

    [When("the organizer tries to publish the program")]
    public async Task WhenTheOrganizerTriesToPublishTheProgram()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/status",
            new ChangeConferenceStatusDto { Status = ConferenceStatus.ProgramPublished }
        );
    }

    [Then("the conference request is refused because no talk is accepted")]
    public async Task ThenTheRequestIsRefusedBecauseNoTalkIsAccepted()
    {
        var problem = await state.LastResponse.Content.ReadFromJsonAsync<ProblemDetails>(
            ResponseJsonOptions
        );
        Assert.NotNull(problem);
        Assert.Contains("at least one accepted talk", problem.Detail);
    }

    private Task<HttpResponseMessage> Waitlist(Guid talkId) =>
        httpClient.PutAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{talkId}/waitlist",
            content: null
        );
}
