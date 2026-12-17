using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Conference.Application.GetConferenceTalks;
using ConferenceExample.Conference.Domain.ConferenceManagement;
using ConferenceExample.Conference.Domain.TalkManagement;
using ConferenceExample.Conference.Domain.ValueObjects.Ids;
using ConferenceExample.Talk.Persistence.Projections;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Conference;

/// <summary>
/// The organizer's internal review of a submission. It is a read model of the Conference context
/// fed by the conference's events, so what the organizer sees is polled, in the database and
/// through the API. That nobody else sees it is checked by looking at what the speaker's side
/// returns and stores, and at the public program.
/// </summary>
[Binding]
public class ConferenceTalkReviewSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private string? _lastComment;

    [When("the organizer reviews the talk with {int} stars and the comment {string}")]
    public async Task WhenTheOrganizerReviewsTheTalk(int stars, string comment) =>
        await ReviewAsOrganizerSucceeds(stars, comment);

    [When("the organizer rates the talk with {int} stars")]
    public async Task WhenTheOrganizerRatesTheTalk(int stars) =>
        await ReviewAsOrganizerSucceeds(stars, null);

    [When("the organizer comments on the talk {string}")]
    public async Task WhenTheOrganizerCommentsOnTheTalk(string comment) =>
        await ReviewAsOrganizerSucceeds(null, comment);

    [When("the organizer takes the review of the talk back")]
    public async Task WhenTheOrganizerTakesTheReviewBack() =>
        await ReviewAsOrganizerSucceeds(null, null);

    [When("the organizer reviews the talk with {int} stars and a comment of {int} characters")]
    public async Task WhenTheOrganizerReviewsTheTalkWithALongComment(int stars, int length) =>
        await ReviewAsOrganizerSucceeds(stars, new string('x', length));

    [When(
        "the organizer tries to review the talk with {int} stars and a comment of {int} characters"
    )]
    public async Task WhenTheOrganizerTriesToReviewTheTalkWithALongComment(int stars, int length)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await Review(state.TalkId, stars, new string('x', length));
    }

    [When("the organizer tries to rate the talk with {int} stars")]
    public async Task WhenTheOrganizerTriesToRateTheTalk(int stars)
    {
        state.SignInAsOrganizer();
        state.LastResponse = await Review(state.TalkId, stars, null);
    }

    [When("the other organizer tries to review the talk with {int} stars")]
    public async Task WhenTheOtherOrganizerTriesToReviewTheTalk(int stars)
    {
        state.SignInAsOtherOrganizer();
        state.LastResponse = await Review(state.TalkId, stars, null);
    }

    [When("the speaker tries to review the talk with {int} stars")]
    public async Task WhenTheSpeakerTriesToReviewTheTalk(int stars)
    {
        state.SignInAsSpeaker();
        state.LastResponse = await Review(state.TalkId, stars, null);
    }

    [When("the organizer tries to review a talk that is not part of the conference")]
    public async Task WhenTheOrganizerTriesToReviewAnUnknownTalk()
    {
        state.SignInAsOrganizer();
        state.LastResponse = await Review(Guid.CreateVersion7(), 3, null);
    }

    [Then(
        "the conference talks eventually show the talk {string} with {int} stars and the comment {string}"
    )]
    public Task ThenTheTalksShowTheReview(string title, int stars, string comment) =>
        WaitForReview(title, stars, comment);

    [Then("the conference talks eventually show the talk {string} with {int} stars and no comment")]
    public Task ThenTheTalksShowTheRatingOnly(string title, int stars) =>
        WaitForReview(title, stars, null);

    [Then(
        "the conference talks eventually show the talk {string} with no rating and the comment {string}"
    )]
    public Task ThenTheTalksShowTheCommentOnly(string title, string comment) =>
        WaitForReview(title, null, comment);

    [Then("the conference talks eventually show the talk {string} without a review")]
    public Task ThenTheTalksShowNoReview(string title) => WaitForReview(title, null, null);

    [Then(
        "the conference talks eventually show the talk {string} with {int} stars and a comment of {int} characters"
    )]
    public Task ThenTheTalksShowALongComment(string title, int stars, int length) =>
        WaitForReview(title, stars, new string('x', length));

    [Then("the speaker's submissions of the talk do not mention the review")]
    public async Task ThenTheSpeakersSubmissionsDoNotMentionTheReview()
    {
        state.SignInAsSpeaker();
        AssertNoReview(await httpClient.GetStringAsync($"/api/talks/{state.TalkId}/submissions"));
    }

    [Then("the other speaker's submissions of the talk do not mention the review")]
    public async Task ThenTheOtherSpeakersSubmissionsDoNotMentionTheReview()
    {
        state.SignInAsOtherSpeaker();
        AssertNoReview(await httpClient.GetStringAsync($"/api/talks/{state.TalkId}/submissions"));
    }

    [Then("the list of the speaker's talks does not mention the review")]
    public async Task ThenTheListOfTheSpeakersTalksDoesNotMentionTheReview()
    {
        state.SignInAsSpeaker();
        AssertNoReview(await httpClient.GetStringAsync("/api/talks/my-talks?page=1&pageSize=50"));
    }

    [Then("the public program does not mention the review")]
    public async Task ThenTheProgramDoesNotMentionTheReview()
    {
        state.SignOut();
        AssertNoReview(
            await httpClient.GetStringAsync($"/api/conferences/{state.ConferenceId}/program")
        );
    }

    [Then("the submission document in the database does not mention the review")]
    public async Task ThenTheSubmissionDocumentDoesNotMentionTheReview()
    {
        using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        var collection = database.GetCollection<BsonDocument>(
            TalkSubmissionDocument.CollectionName
        );

        var id = TalkSubmissionDocument.BuildId(state.TalkId, state.ConferenceId);
        var document = await collection.Find(new BsonDocument("_id", id)).FirstOrDefaultAsync();

        Assert.NotNull(document);
        AssertNoReview(document.ToJson());
    }

    private void AssertNoReview(string content)
    {
        Assert.DoesNotContain("rating", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("review", content, StringComparison.OrdinalIgnoreCase);
        if (_lastComment is not null)
        {
            Assert.DoesNotContain(_lastComment, content);
        }
    }

    private async Task ReviewAsOrganizerSucceeds(int? stars, string? comment)
    {
        state.SignInAsOrganizer();
        var response = await Review(state.TalkId, stars, comment);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        _lastComment = comment?.Trim() is { Length: > 0 } trimmed ? trimmed : null;
    }

    private Task<HttpResponseMessage> Review(Guid talkId, int? stars, string? comment) =>
        httpClient.PutAsJsonAsync(
            $"/api/conferences/{state.ConferenceId}/talks/{talkId}/review",
            new { Rating = stars, Comment = comment }
        );

    private async Task WaitForReview(string title, int? rating, string? comment)
    {
        var readModel = await Eventually.Succeeds(
            async () =>
            {
                using var scope = AcceptanceTestEnvironment.Factory.Services.CreateScope();
                var repository =
                    scope.ServiceProvider.GetRequiredService<IConferenceTalkReadModelRepository>();
                var talks = await repository.GetByConferenceId(
                    new ConferenceId(new GuidV7(state.ConferenceId))
                );
                return talks.FirstOrDefault(t =>
                    t.Title == title && t.Rating == rating && t.ReviewComment == comment
                );
            },
            $"Talk {title} with the expected review in the conference's talk read model in the database"
        );
        Assert.Equal(rating, readModel.Rating);
        Assert.Equal(comment, readModel.ReviewComment);

        state.SignInAsOrganizer();
        var talk = await Eventually.Succeeds(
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

                return page?.Items.FirstOrDefault(t =>
                    t.Title == title && t.Rating == rating && t.ReviewComment == comment
                );
            },
            $"GET /api/conferences/{state.ConferenceId}/talks showing the expected review of {title}"
        );
        Assert.Equal(rating, talk.Rating);
        Assert.Equal(comment, talk.ReviewComment);
    }
}
