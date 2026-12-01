using ConferenceExample.Conference.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps the Conference aggregate's <see cref="NotPartOfConferenceException"/> (a room, talk or talk type
/// that is not part of the conference) to a 404 Not Found response. Lookups of whole aggregates
/// and ownership checks don't throw — they return a <c>Result</c> (see <see cref="ResultExtensions"/>).
/// </summary>
public class NotPartOfConferenceExceptionHandler : IExceptionHandler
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
}
