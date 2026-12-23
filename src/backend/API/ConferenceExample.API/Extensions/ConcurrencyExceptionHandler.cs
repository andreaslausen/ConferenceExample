using ConferenceExample.EventStore;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps <see cref="ConcurrencyException"/> (an optimistic-concurrency conflict on the event
/// store) to a 409 Conflict response.
/// </summary>
public partial class ConcurrencyExceptionHandler(ILogger<ConcurrencyExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not ConcurrencyException)
        {
            return false;
        }

        Log(logger, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = exception.Message,
            },
            cancellationToken
        );

        return true;
    }

    // An expected refusal, so no stack trace: the type and the message say what happened.
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Concurrency conflict on {Method} {Path}: {Reason}"
    )]
    private static partial void Log(ILogger logger, string method, PathString path, string reason);
}
