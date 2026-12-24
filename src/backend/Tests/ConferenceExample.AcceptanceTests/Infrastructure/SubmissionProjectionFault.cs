namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// Makes the Talk context's projection of a new submission fail once, while every other subscriber
/// of the same event carries on. Armed by a scenario, disarmed before each one.
/// </summary>
public class SubmissionProjectionFault
{
    private int _failuresLeft;

    public void ArmForNextSubmission() => Interlocked.Exchange(ref _failuresLeft, 1);

    public void Reset() => Interlocked.Exchange(ref _failuresLeft, 0);

    public bool TryTrigger() => Interlocked.Exchange(ref _failuresLeft, 0) == 1;
}
