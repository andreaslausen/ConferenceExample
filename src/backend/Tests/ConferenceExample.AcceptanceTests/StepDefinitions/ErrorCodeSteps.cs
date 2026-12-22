using System.Text.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using Reqnroll;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions;

/// <summary>
/// Checks the stable <c>errorCode</c> the API adds to a refusal (as an extension of the
/// ProblemDetails, or a member of the registration's error response), which the UI maps to its
/// German texts. The English message stays what people read in the API's own responses.
/// </summary>
[Binding]
public class ErrorCodeSteps(ScenarioState state)
{
    [Then("the refusal carries the error code {string}")]
    public async Task ThenTheRefusalCarriesTheErrorCode(string expected)
    {
        var body = await ReadBody();

        Assert.True(
            body.TryGetProperty("errorCode", out var code),
            $"The response has no errorCode: {body}"
        );
        Assert.Equal(expected, code.GetString());
    }

    [Then("the refusal carries no error code")]
    public async Task ThenTheRefusalCarriesNoErrorCode()
    {
        var body = await ReadBody();

        Assert.False(
            body.TryGetProperty("errorCode", out var code) && code.ValueKind != JsonValueKind.Null,
            $"The response has an errorCode: {body}"
        );
    }

    // Other steps may have read the body already, so it is read as text, which can be repeated.
    private async Task<JsonElement> ReadBody() =>
        JsonDocument.Parse(await state.LastResponse.Content.ReadAsStringAsync()).RootElement;
}
