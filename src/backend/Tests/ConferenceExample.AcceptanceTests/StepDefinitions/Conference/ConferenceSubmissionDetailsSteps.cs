using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetConferenceProgram;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.Conference.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// What the organizer's list of submissions and the public program show of a talk's language,
/// level, notes for the organizer, and of the speakers' company and links: all of it as it was when
/// the talk was submitted. An empty text in a step stands for "not stated".
/// </summary>
[Binding]
public class ConferenceSubmissionDetailsSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [Then(
        "the organizer sees the talk {string} with the language {string}, the level {string} and the notes {string}"
    )]
    public async Task ThenTheOrganizerSeesTheTalkDetails(
        string title,
        string language,
        string level,
        string notes
    )
    {
        // Straight from the database — confirms the projection landed in MongoDB.
        var document = await WaitForDocument(d =>
            d.Title == title
            && (d.Language ?? "") == language
            && (d.Level ?? "") == level
            && (d.OrganizerNotes ?? "") == notes
        );
        Assert.Equal(title, document.Title);

        // And through the API's own read path.
        var talk = await WaitForListed(t => t.Title == title);
        Assert.Equal(language, talk.Language ?? "");
        Assert.Equal(level, talk.Level ?? "");
        Assert.Equal(notes, talk.OrganizerNotes ?? "");
    }

    [Then("the organizer sees the speaker of the talk from {string} with the links {string}")]
    public async Task ThenTheOrganizerSeesTheSpeakersCompanyAndLinks(string company, string links)
    {
        var document = await WaitForDocument(_ => true);
        Assert.Equal(company, document.SpeakerCompany ?? "");
        Assert.Equal(SplitLinks(links), document.SpeakerLinks);

        var talk = await WaitForListed(_ => true);
        Assert.Equal(company, talk.SpeakerCompany ?? "");
        Assert.Equal(SplitLinks(links), talk.SpeakerLinks);
    }

    [Then("the organizer sees the co-speaker of the talk from {string} with the links {string}")]
    public async Task ThenTheOrganizerSeesTheCoSpeakersCompanyAndLinks(string company, string links)
    {
        var document = await WaitForDocument(_ => true);
        var coSpeaker = Assert.Single(document.CoSpeakers);
        Assert.Equal(company, coSpeaker.Company ?? "");
        Assert.Equal(SplitLinks(links), coSpeaker.Links);

        var talk = await WaitForListed(_ => true);
        var listed = Assert.Single(talk.CoSpeakers);
        Assert.Equal(company, listed.Company ?? "");
        Assert.Equal(SplitLinks(links), listed.Links);
    }

    [Then(
        "the public program shows the talk {string} in the language {string} at the level {string}"
    )]
    public async Task ThenTheProgramShowsLanguageAndLevel(
        string title,
        string language,
        string level
    )
    {
        state.SignOut();

        var entry = await Eventually.Succeeds(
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

        Assert.Equal(language, entry.Language ?? "");
        Assert.Equal(level, entry.Level ?? "");
    }

    [Then("the public program does not reveal the notes {string}")]
    public async Task ThenTheProgramDoesNotRevealTheNotes(string notes)
    {
        state.SignOut();
        var program = await httpClient.GetStringAsync(
            $"/api/conferences/{state.ConferenceId}/program"
        );

        Assert.DoesNotContain(notes, program);
        Assert.DoesNotContain("notes", program, StringComparison.OrdinalIgnoreCase);
    }

    [Then("the public program does not reveal the company or the links of the speaker")]
    public async Task ThenTheProgramDoesNotRevealCompanyOrLinks()
    {
        state.SignOut();
        var program = await httpClient.GetStringAsync(
            $"/api/conferences/{state.ConferenceId}/program"
        );

        Assert.DoesNotContain("company", program, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("links", program, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("example.com", program, StringComparison.OrdinalIgnoreCase);
    }

    [Then("the speaker's submissions of the talk do not reveal the notes {string}")]
    public async Task ThenTheSubmissionsDoNotRevealTheNotes(string notes)
    {
        state.SignInAsSpeaker();
        var submissions = await httpClient.GetStringAsync($"/api/talks/{state.TalkId}/submissions");

        Assert.DoesNotContain(notes, submissions);
    }

    [When("the other organizer tries to list the conference talks")]
    public async Task WhenTheOtherOrganizerTriesToListTheTalks()
    {
        state.SignInAsOtherOrganizer();
        state.LastResponse = await httpClient.GetAsync(
            $"/api/conferences/{state.ConferenceId}/talks"
        );
    }

    private static List<string> SplitLinks(string links) =>
        links.Length == 0 ? [] : links.Split(", ").ToList();

    private Task<ConferenceTalkDocument> WaitForDocument(
        Func<ConferenceTalkDocument, bool> matches
    ) =>
        Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<IConferenceTalkDocumentRepository>();
                var document = await repository.Get(state.ConferenceId, state.TalkId);
                return document is not null && matches(document) ? document : null;
            },
            $"Talk {state.TalkId} appearing in conference {state.ConferenceId} as expected"
        );

    private Task<GetConferenceTalksDto> WaitForListed(Func<GetConferenceTalksDto, bool> matches)
    {
        state.SignInAsOrganizer();

        return Eventually.Succeeds(
            async () =>
            {
                var response = await httpClient.GetAsync(
                    $"/api/conferences/{state.ConferenceId}/talks"
                );
                if (response.StatusCode != HttpStatusCode.OK)
                    return null;

                var page = await response.Content.ReadFromJsonAsync<
                    PagedResult<GetConferenceTalksDto>
                >(ResponseJsonOptions);
                return page?.Items.FirstOrDefault(t => t.Id == state.TalkId && matches(t));
            },
            $"GET /api/conferences/{state.ConferenceId}/talks listing the talk as expected"
        );
    }
}
