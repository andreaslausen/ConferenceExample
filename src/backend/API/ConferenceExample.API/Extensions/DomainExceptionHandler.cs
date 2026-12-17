using ConferenceExample.Conference.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SpeakerDomainException = ConferenceExample.Speaker.Domain.DomainException;
using TalkDomainException = ConferenceExample.Talk.Domain.DomainException;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Maps any bounded context's <c>DomainException</c> (a business rule was violated given the
/// current state of the aggregate) to a 409 Conflict response.
/// </summary>
/// <remarks>
/// This mapping holds today because every current <c>DomainException</c> describes a conflict
/// with the aggregate's current state. If a future <c>DomainException</c> describes a business
/// rule violation that is not a state conflict, revisit this mapping (and possibly introduce a
/// more specific exception type) rather than defaulting it to 409.
/// </remarks>
public partial class DomainExceptionHandler(ILogger<DomainExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not (DomainException or SpeakerDomainException or TalkDomainException))
        {
            return false;
        }

        Log(
            logger,
            httpContext.Request.Method,
            httpContext.Request.Path,
            exception.GetType().Name,
            exception.Message
        );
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
        Message = "Business rule violated on {Method} {Path} ({ExceptionType}): {Reason}"
    )]
    private static partial void Log(
        ILogger logger,
        string method,
        PathString path,
        string exceptionType,
        string reason
    );
}
