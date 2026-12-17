using Serilog.Core;
using Serilog.Events;

namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// A Serilog sink the API's logger writes to besides console and file (picked up through
/// <c>ReadFrom.Services</c>), so a scenario can assert on what the API logged.
/// </summary>
public class CapturedLogEvents : ILogEventSink
{
    private readonly Lock _lock = new();
    private readonly List<LogEvent> _events = [];

    public void Emit(LogEvent logEvent)
    {
        lock (_lock)
        {
            _events.Add(logEvent);
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _events.Clear();
        }
    }

    public IReadOnlyList<LogEvent> Snapshot()
    {
        lock (_lock)
        {
            return [.. _events];
        }
    }
}
