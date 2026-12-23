using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps <see cref="ArgumentException"/> thrown by value object constructors on invalid input to
/// a 400 Bad Request response.
/// </summary>
public partial class ValidationExceptionHandler(ILogger<ValidationExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not ArgumentException)
        {
            return false;
        }

        Log(logger, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = exception.Message,
            },
            cancellationToken
        );

        return true;
    }

    // An expected refusal, so no stack trace: the type and the message say what happened.
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Invalid input on {Method} {Path}: {Reason}"
    )]
    private static partial void Log(ILogger logger, string method, PathString path, string reason);
}
