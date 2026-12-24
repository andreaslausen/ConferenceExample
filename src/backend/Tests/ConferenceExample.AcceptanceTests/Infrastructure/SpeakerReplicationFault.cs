namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// Keeps the Conference context from storing speaker profiles, so that its copy lags behind. Set by
/// a scenario, cleared before each one.
/// </summary>
public class SpeakerReplicationFault
{
    private volatile bool _active;

    public bool IsActive => _active;

    public void Start() => _active = true;

    public void Stop() => _active = false;
}
