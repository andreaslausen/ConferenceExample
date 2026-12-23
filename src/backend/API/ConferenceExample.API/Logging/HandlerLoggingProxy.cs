using System.Diagnostics;
using System.Reflection;
using ConferenceExample.EventStore;

namespace ConferenceExample.API.Logging;

/// <summary>
/// Wraps a command, query or event handler and writes one log line per call, so that no handler
/// has to log by itself and a new handler cannot forget it (see <see cref="HandlerLoggingExtensions"/>).
/// </summary>
/// <remarks>
/// The line says what was handled and how it ended, never what it contained: only the name of the
/// command or event type, the aggregate id of an event, the outcome and the duration. A command
/// carries passwords, e-mail addresses or free text; the request log already has the route.
/// <list type="bullet">
///   <item>Command: <c>Information</c>; a refusal as a <c>Result</c> says which error, a
///   <c>Forbidden</c> one is a <c>Warning</c>.</item>
///   <item>Event: <c>Information</c>, one line per handler that processed the event.</item>
///   <item>Query: <c>Debug</c>, because the request log already has one line per query.</item>
/// </list>
/// An exception is not logged here. It passes through unchanged and is logged where it is
/// handled: by the API's exception handlers for the expected ones, by the exception middleware or
/// the event bus for the unexpected ones, each with its stack trace, exactly once.
/// </remarks>
public partial class HandlerLoggingProxy : DispatchProxy
{
    private static readonly MethodInfo ObserveResultMethod = typeof(HandlerLoggingProxy).GetMethod(
        nameof(ObserveResult),
        BindingFlags.NonPublic | BindingFlags.Instance
    )!;

    private object _inner = null!;
    private ILogger _logger = null!;
    private string _handlerName = null!;
    private HandlerKind _kind;

    /// <summary>Creates the proxy for <paramref name="serviceType"/> around <paramref name="inner"/>.</summary>
    internal static object Create(Type serviceType, object inner, ILoggerFactory loggerFactory)
    {
        var proxy = Create(serviceType, typeof(HandlerLoggingProxy));
        var self = (HandlerLoggingProxy)proxy;
        self._inner = inner;
        // The category is the handler's own class, so a level can be set per bounded context
        // ("ConferenceExample.Talk": "Warning") without touching the handler.
        self._logger = loggerFactory.CreateLogger(inner.GetType());
        self._handlerName = inner.GetType().Name;
        self._kind = KindOf(serviceType);
        return proxy;
    }

    internal static HandlerKind KindOf(Type serviceType) =>
        serviceType.Name.EndsWith("EventHandler", StringComparison.Ordinal) ? HandlerKind.Event
        : serviceType.Name.EndsWith("QueryHandler", StringComparison.Ordinal) ? HandlerKind.Query
        : HandlerKind.Command;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);

        var started = Stopwatch.GetTimestamp();
        object? returned;
        try
        {
            returned = targetMethod.Invoke(_inner, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System
                .Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException)
                .Throw();
            throw;
        }

        var input = args is { Length: > 0 } ? args[0] : null;
        return returned switch
        {
            Task task when task.GetType() == typeof(Task) => Observe(task, input, started),
            Task task => ObserveResultMethod
                .MakeGenericMethod(task.GetType().GetGenericArguments()[0])
                .Invoke(this, [task, input, started]),
            _ => returned,
        };
    }

    private async Task Observe(Task task, object? input, long started)
    {
        await task;
        LogHandled(input, null, started);
    }

    private async Task<T> ObserveResult<T>(Task<T> task, object? input, long started)
    {
        var result = await task;
        LogHandled(input, result, started);
        return result;
    }

    private void LogHandled(object? input, object? result, long started)
    {
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var refusal = Refusal.From(result);

        switch (_kind)
        {
            case HandlerKind.Event when input is StoredEvent stored:
                LogEventHandled(
                    _logger,
                    _handlerName,
                    stored.EventType,
                    stored.AggregateId,
                    stored.Version,
                    elapsed
                );
                break;
            case HandlerKind.Command when refusal is { Type: "Forbidden" }:
                LogCommandRefusedAsForbidden(_logger, CommandName(input), refusal.Code, elapsed);
                break;
            case HandlerKind.Command when refusal is not null:
                LogCommandRefused(_logger, CommandName(input), refusal.Type, refusal.Code, elapsed);
                break;
            case HandlerKind.Command:
                LogCommandHandled(_logger, CommandName(input), elapsed);
                break;
            case HandlerKind.Query:
                LogQueryHandled(_logger, CommandName(input), elapsed);
                break;
        }
    }

    private static string CommandName(object? input) => input?.GetType().Name ?? "unknown";

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Command {Command} handled in {ElapsedMs:0.0} ms"
    )]
    private static partial void LogCommandHandled(ILogger logger, string command, double elapsedMs);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Command {Command} refused as {ErrorType} ({ErrorCode}) in {ElapsedMs:0.0} ms"
    )]
    private static partial void LogCommandRefused(
        ILogger logger,
        string command,
        string? errorType,
        string? errorCode,
        double elapsedMs
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Command {Command} refused as Forbidden ({ErrorCode}) in {ElapsedMs:0.0} ms"
    )]
    private static partial void LogCommandRefusedAsForbidden(
        ILogger logger,
        string command,
        string? errorCode,
        double elapsedMs
    );

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "{Handler} handled {EventType} (aggregate {AggregateId}, version {Version}) in {ElapsedMs:0.0} ms"
    )]
    private static partial void LogEventHandled(
        ILogger logger,
        string handler,
        string eventType,
        Guid aggregateId,
        long version,
        double elapsedMs
    );

    [LoggerMessage(Level = LogLevel.Debug, Message = "Query {Query} handled in {ElapsedMs:0.0} ms")]
    private static partial void LogQueryHandled(ILogger logger, string query, double elapsedMs);
}
