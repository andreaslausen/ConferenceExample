using ConferenceExample.API.Extensions;
using ConferenceExample.API.Logging;
using ConferenceExample.Authentication;
using ConferenceExample.Conference.Application;
using ConferenceExample.Conference.Persistence;
using ConferenceExample.EventStore;
using ConferenceExample.Speaker.Application;
using ConferenceExample.Speaker.Persistence;
using ConferenceExample.Talk.Application;
using ConferenceExample.Talk.Persistence;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

// Bootstrap logger: covers the start-up until the host has read the configuration, so that a
// failure while configuring or building the host is logged, too. UseSerilog below replaces it with
// the configured logger.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Level, overrides and sinks come from the "Serilog" section of appsettings*.json and the
    // environment (Serilog__MinimumLevel__Default=Debug), not from code.
    builder.Host.UseSerilog(
        (context, services, configuration) =>
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
    );

    builder.Services.AddControllers();
    builder.Services.AddOpenApi();
    builder.Services.AddExceptionHandler<AuthorizationExceptionHandler>();
    builder.Services.AddExceptionHandler<NotPartOfConferenceExceptionHandler>();
    builder.Services.AddExceptionHandler<DomainExceptionHandler>();
    builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
    builder.Services.AddExceptionHandler<ConcurrencyExceptionHandler>();
    builder.Services.AddProblemDetails();

    // The clock handlers read "now" from, so deadlines are judged by a time source that can be replaced.
    builder.Services.TryAddSingleton(TimeProvider.System);
    builder.Services.AddEventStore(builder.Configuration);
    builder.Services.AddAuthenticationServices(builder.Configuration);
    builder.Services.AddConferencePersistence();
    builder.Services.AddConferenceApplication();
    builder.Services.AddTalkPersistence();
    builder.Services.AddTalkApplication();
    builder.Services.AddSpeakerPersistence();
    builder.Services.AddSpeakerApplication();

    // After every registration of a handler: puts the log line of a command, query or event handler
    // in front of it (see HandlerLoggingProxy).
    builder.Services.AddHandlerLogging();

    builder.Services.AddCors(options =>
    {
        if (builder.Environment.IsDevelopment())
        {
            options.AddDefaultPolicy(policy =>
                policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()
            );
        }
        else
        {
            var frontendUrl = builder.Configuration["Frontend:Url"] ?? "https://localhost:5173";
            options.AddDefaultPolicy(policy =>
                policy.WithOrigins(frontendUrl).AllowAnyMethod().AllowAnyHeader()
            );
        }
    });

    var app = builder.Build();
    app.AddEventBusSubscriptions();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    // First, so that the one line per request carries the final status, also of an answer that an
    // exception handler wrote.
    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            diagnosticContext.Set(
                "TraceId",
                System.Diagnostics.Activity.Current?.TraceId.ToString()
                    ?? httpContext.TraceIdentifier
            );
    });
    app.UseExceptionHandler();
    app.UseHttpsRedirection();
    app.UseCors();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    if (
        !app.Environment.IsDevelopment()
        && builder.Configuration["Jwt:Secret"]
            == ConferenceExample.Authentication.ServiceCollectionExtensions.DefaultDemoJwtSecret
    )
    {
        app.Logger.LogWarning(
            "Jwt:Secret is still set to the default demo value. Configure a unique secret "
                + "(e.g. via the Jwt__Secret environment variable) before exposing this to real users."
        );
    }

    app.Run();
    return 0;
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    // HostAbortedException: the test host and the OpenAPI generation stop the host on purpose.
    Log.Fatal(ex, "The API terminated unexpectedly");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

// Make Program class accessible for integration tests
public partial class Program { }
