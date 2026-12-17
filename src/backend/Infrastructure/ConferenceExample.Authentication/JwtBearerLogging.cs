using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ConferenceExample.Authentication;

/// <summary>
/// Logs the requests the token check turns away (rejected token, authenticated but not allowed).
/// A token or any of its claims is never logged; only the kind of failure and the path are.
/// </summary>
internal static partial class JwtBearerLogging
{
    public static JwtBearerEvents Events() =>
        new()
        {
            OnAuthenticationFailed = context =>
            {
                LogTokenRejected(
                    Logger(context.HttpContext),
                    context.Exception.GetType().Name,
                    context.Request.Path
                );
                return Task.CompletedTask;
            },
            OnForbidden = context =>
            {
                LogForbidden(Logger(context.HttpContext), context.Request.Path);
                return Task.CompletedTask;
            },
        };

    private static ILogger Logger(HttpContext httpContext) =>
        httpContext
            .RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("ConferenceExample.Authentication.JwtBearer");

    [LoggerMessage(Level = LogLevel.Warning, Message = "Token rejected for {Path}: {FailureType}")]
    private static partial void LogTokenRejected(
        ILogger logger,
        string failureType,
        PathString path
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Access to {Path} refused: the user's role is not allowed"
    )]
    private static partial void LogForbidden(ILogger logger, PathString path);
}
