using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps <see cref="UnauthorizedAccessException"/> thrown by the authentication infrastructure
/// (e.g. a missing or malformed claim in the user's token) to a 403 Forbidden response. Ownership
/// checks in the application layer ("you are not the organizer of this conference") don't throw;
/// they return <c>Error.Forbidden</c> as a <c>Result</c>.
/// </summary>
public partial class AuthorizationExceptionHandler(ILogger<AuthorizationExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not UnauthorizedAccessException)
        {
            return false;
        }

        Log(logger, httpContext.Request.Method, httpContext.Request.Path, exception.Message);
        httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Forbidden",
                Detail = exception.Message,
            },
            cancellationToken
        );

        return true;
    }

    // An expected refusal, so no stack trace: the type and the message say what happened.
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Access refused on {Method} {Path}: {Reason}"
    )]
    private static partial void Log(ILogger logger, string method, PathString path, string reason);
}
