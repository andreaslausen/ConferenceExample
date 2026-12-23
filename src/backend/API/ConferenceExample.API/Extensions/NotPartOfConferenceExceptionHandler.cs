using ConferenceExample.Conference.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps the Conference aggregate's <see cref="NotPartOfConferenceException"/> (a room, talk or talk type
/// that is not part of the conference) to a 404 Not Found response. Lookups of whole aggregates
/// and ownership checks don't throw — they return a <c>Result</c> (see <see cref="ResultExtensions"/>).
/// </summary>
public partial class NotPartOfConferenceExceptionHandler(
    ILogger<NotPartOfConferenceExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not NotPartOfConferenceException)
        {
            return false;
        }

        Log(logger, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = exception.Message,
            },
            cancellationToken
        );

        return true;
    }

    // An expected refusal, so no stack trace: the type and the message say what happened.
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Not part of the conference on {Method} {Path}: {Reason}"
    )]
    private static partial void Log(ILogger logger, string method, PathString path, string reason);
}
