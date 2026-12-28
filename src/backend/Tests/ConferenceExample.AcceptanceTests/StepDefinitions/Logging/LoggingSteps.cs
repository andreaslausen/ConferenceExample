using System.Net.Http.Json;
using ConferenceExample.AcceptanceTests.Infrastructure;
using ConferenceExample.API.Controllers;
using ConferenceExample.Authentication;
using Reqnroll;
using Serilog.Events;
using Xunit;

namespace ConferenceExample.AcceptanceTests.StepDefinitions.Logging;

[Binding]
public class LoggingSteps(HttpClient httpClient, ScenarioState state)
{
    private const string RequestLoggingSource = "Serilog.AspNetCore.RequestLoggingMiddleware";

    private static CapturedLogEvents Logs => AcceptanceTestEnvironment.Factory.Logs;

    [Given("someone registered with the email {string} and the password {string}")]
    public async Task GivenSomeoneRegistered(string email, string password)
    {
        state.SignOut();
        var response = await httpClient.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto(email, password, UserRole.Speaker)
        );
        response.EnsureSuccessStatusCode();
    }

    [When("someone logs in with the email {string} and the password {string}")]
    public async Task WhenSomeoneLogsIn(string email, string password)
    {
        state.SignOut();
        state.LastResponse = await httpClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto(email, password)
        );
    }

    [Then("the API logged exactly one request line for {string} with status {int}")]
    public async Task ThenTheApiLoggedOneRequestLine(string route, int statusCode)
    {
        var parts = route.Split(' ', 2);

        // The line is written after the response has been sent, so the client may be faster.
        var lines = await Eventually.Succeeds(
            () =>
            {
                var found = Logs.Snapshot()
                    .Where(e => SourceContext(e) == RequestLoggingSource)
                    .Where(e => Property(e, "RequestMethod") == parts[0])
                    .Where(e => Property(e, "RequestPath") == parts[1])
                    .ToList();
                return Task.FromResult(found.Count > 0 ? found : null);
            },
            $"A request line for {route}"
        );

        var line = Assert.Single(lines);
        Assert.Equal(statusCode.ToString(), Property(line, "StatusCode"));
        Assert.Equal(LogEventLevel.Information, line.Level);
    }

    [Then("the API logged the command {string}")]
    public async Task ThenTheApiLoggedTheCommand(string command) =>
        await Eventually.Succeeds(
            () =>
                Task.FromResult(
                    Logs.Snapshot()
                        .FirstOrDefault(e =>
                            e.Level == LogEventLevel.Information
                            && Property(e, "Command") == command
                        )
                ),
            $"A log line for the command {command}"
        );

    [Then("the API logged a warning about the failed login")]
    public async Task ThenTheApiLoggedAWarningAboutTheFailedLogin() =>
        await Eventually.Succeeds(
            () =>
                Task.FromResult(
                    Logs.Snapshot()
                        .FirstOrDefault(e =>
                            e.Level == LogEventLevel.Warning
                            && e.MessageTemplate.Text.StartsWith(
                                "Login failed",
                                StringComparison.Ordinal
                            )
                        )
                ),
            "A warning about the failed login"
        );

    [Then("the API logged the failed delivery of {string} on attempt {int} as {word}")]
    public async Task ThenTheApiLoggedTheFailedDelivery(string eventType, int attempt, string level)
    {
        var line = await Eventually.Succeeds(
            () =>
                Task.FromResult(
                    FailedDeliveries()
                        .FirstOrDefault(e =>
                            Property(e, "EventType") == eventType
                            && Property(e, "Attempts") == attempt.ToString()
                        )
                ),
            $"A log line for failed attempt {attempt} to deliver {eventType}"
        );

        Assert.Equal(Enum.Parse<LogEventLevel>(level), line.Level);
    }

    [Then("the API logged failed deliveries as warnings only")]
    public void ThenTheApiLoggedFailedDeliveriesAsWarningsOnly()
    {
        Assert.NotEmpty(FailedDeliveries());
        Assert.DoesNotContain(Logs.Snapshot(), e => e.Level >= LogEventLevel.Error);
    }

    private static IEnumerable<LogEvent> FailedDeliveries() =>
        Logs.Snapshot()
            .Where(e => e.MessageTemplate.Text.StartsWith("Delivery of", StringComparison.Ordinal));

    [Then("no log line contains {string}")]
    public void ThenNoLogLineContains(string text)
    {
        var offending = Logs.Snapshot()
            .Where(e =>
                e.RenderMessage().Contains(text, StringComparison.Ordinal)
                || e.Properties.Values.Any(v =>
                    v.ToString().Contains(text, StringComparison.Ordinal)
                )
            )
            .Select(e => e.RenderMessage())
            .ToList();

        Assert.Empty(offending);
    }

    private static string? SourceContext(LogEvent logEvent) => Property(logEvent, "SourceContext");

    /// <summary>A scalar property as plain text (strings without their quotes).</summary>
    private static string? Property(LogEvent logEvent, string name) =>
        logEvent.Properties.TryGetValue(name, out var value)
            ? value is ScalarValue { Value: { } scalar }
                ? scalar.ToString()
                : value.ToString()
            : null;
}
