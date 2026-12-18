namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// The API's clock in the acceptance tests: the real time, shifted by whatever a scenario asked
/// for. Only the handlers that read "now" from the <see cref="TimeProvider"/> are affected; events
/// still carry the real time they were raised at.
/// </summary>
public class AdjustableTimeProvider : TimeProvider
{
    private TimeSpan _shift = TimeSpan.Zero;

    public void Shift(TimeSpan by) => _shift = by;

    public void Reset() => _shift = TimeSpan.Zero;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _shift;
}
