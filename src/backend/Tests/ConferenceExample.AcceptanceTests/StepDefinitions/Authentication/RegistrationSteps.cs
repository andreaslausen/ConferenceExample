using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Authentication;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Authentication;

[Binding]
public class RegistrationSteps(HttpClient httpClient, ScenarioState state)
{
    private static readonly JsonSerializerOptions ResponseJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    [When("someone registers with the email {string} and the password {string}")]
    public async Task WhenSomeoneRegisters(string email, string password)
    {
        state.SignOut();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto(email, password, UserRole.Speaker)
        );
    }

    [Then("the registration succeeds")]
    public async Task ThenTheRegistrationSucceeds()
    {
        Assert.Equal(HttpStatusCode.OK, state.LastResponse.StatusCode);
        var result = await state.LastResponse.Content.ReadFromJsonAsync<RegisterResponseDto>(
            ResponseJsonOptions
        );
        Assert.False(string.IsNullOrEmpty(result?.Token));
    }

    [Then("the registration is refused with status {int}")]
    public void ThenTheRegistrationIsRefused(int expectedStatusCode) =>
        Assert.Equal(expectedStatusCode, (int)state.LastResponse.StatusCode);

    [Then("the registration error mentions {string}")]
    public async Task ThenTheRegistrationErrorMentions(string expected)
    {
        var error = await state.LastResponse.Content.ReadFromJsonAsync<ErrorResponseDto>(
            ResponseJsonOptions
        );
        Assert.NotNull(error);
        Assert.Contains(expected, error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
