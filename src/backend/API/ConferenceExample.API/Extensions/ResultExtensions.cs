using Microsoft.AspNetCore.Mvc;
using ConferenceError = ConferenceExample.Conference.Domain.Error;
using ConferenceErrorType = ConferenceExample.Conference.Domain.ErrorType;
using ConferenceResult = ConferenceExample.Conference.Domain.Result;
using SpeakerError = ConferenceExample.Speaker.Domain.Error;
using SpeakerErrorType = ConferenceExample.Speaker.Domain.ErrorType;
using SpeakerResult = ConferenceExample.Speaker.Domain.Result;
using TalkError = ConferenceExample.Talk.Domain.Error;
using TalkErrorType = ConferenceExample.Talk.Domain.ErrorType;
using TalkResult = ConferenceExample.Talk.Domain.Result;

namespace ConferenceExample.API.Extensions;

/// <summary>
/// Translates the application layer's <c>Result</c> / <c>Result&lt;T&gt;</c> of each bounded
/// context into an HTTP response: the success callback produces the success response, a failure
/// becomes a <see cref="ProblemDetails"/> (404 for not found, 403 for forbidden, 409 for a
/// conflict with the state of another bounded context's data). A failure that carries a code
/// passes it on as the <c>errorCode</c> extension of the problem (see <see cref="ProblemDetailsExtensions"/>).
/// </summary>
public static class ResultExtensions
{
    public static ActionResult Match(this ConferenceResult result, Func<ActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess() : ToProblem(result.Error);

    public static ActionResult Match<T>(
        this ConferenceExample.Conference.Domain.Result<T> result,
        Func<T, ActionResult> onSuccess
    ) => result.IsSuccess ? onSuccess(result.Value) : ToProblem(result.Error);

    public static ActionResult Match(this SpeakerResult result, Func<ActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess() : ToProblem(result.Error);

    public static ActionResult Match<T>(
        this ConferenceExample.Speaker.Domain.Result<T> result,
        Func<T, ActionResult> onSuccess
    ) => result.IsSuccess ? onSuccess(result.Value) : ToProblem(result.Error);

    public static ActionResult Match(this TalkResult result, Func<ActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess() : ToProblem(result.Error);

    public static ActionResult Match<T>(
        this ConferenceExample.Talk.Domain.Result<T> result,
        Func<T, ActionResult> onSuccess
    ) => result.IsSuccess ? onSuccess(result.Value) : ToProblem(result.Error);

    private static ObjectResult ToProblem(ConferenceError error) =>
        Problem(
            error.Type switch
            {
                ConferenceErrorType.NotFound => StatusCodes.Status404NotFound,
                ConferenceErrorType.Forbidden => StatusCodes.Status403Forbidden,
                ConferenceErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => throw new ArgumentOutOfRangeException(nameof(error)),
            },
            error.Message,
            error.Code
        );

    private static ObjectResult ToProblem(SpeakerError error) =>
        Problem(
            error.Type switch
            {
                SpeakerErrorType.NotFound => StatusCodes.Status404NotFound,
                SpeakerErrorType.Forbidden => StatusCodes.Status403Forbidden,
                _ => throw new ArgumentOutOfRangeException(nameof(error)),
            },
            error.Message
        );

    private static ObjectResult ToProblem(TalkError error) =>
        Problem(
            error.Type switch
            {
                TalkErrorType.NotFound => StatusCodes.Status404NotFound,
                TalkErrorType.Forbidden => StatusCodes.Status403Forbidden,
                TalkErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => throw new ArgumentOutOfRangeException(nameof(error)),
            },
            error.Message,
            error.Code
        );

    private static ObjectResult Problem(int status, string detail, string? code = null)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status switch
            {
                StatusCodes.Status404NotFound => "Not Found",
                StatusCodes.Status409Conflict => "Conflict",
                _ => "Forbidden",
            },
            Detail = detail,
        };

        if (code is not null)
        {
            problem.Extensions[ProblemDetailsExtensions.ErrorCode] = code;
        }

        return new ObjectResult(problem) { StatusCode = status };
    }
}
