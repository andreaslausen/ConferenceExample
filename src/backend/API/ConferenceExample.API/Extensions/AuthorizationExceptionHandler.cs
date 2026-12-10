using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps <see cref="UnauthorizedAccessException"/> thrown by the authentication infrastructure
/// (e.g. a missing or malformed claim in the user's token) to a 403 Forbidden response. Ownership
/// checks in the application layer ("you are not the organizer of this conference") don't throw;
/// they return <c>Error.Forbidden</c> as a <c>Result</c>.
/// </summary>
public class AuthorizationExceptionHandler : IExceptionHandler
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
}
