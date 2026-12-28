namespace ConferenceExample.AcceptanceTests.Infrastructure;

/// <summary>
/// Makes the two dispatchers change the same submission document at the same time: both have read it
/// before either writes, and the conference's decision is written first, the speaker's withdrawal
/// request second. Armed by a scenario for one such pair of writes, disarmed before each one.
/// </summary>
public class SubmissionWriteRace
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private TaskCompletionSource? _requestRead;
    private TaskCompletionSource? _decisionWritten;

    /// <summary>Whether both writes have met, so the scenario really tested the race.</summary>
    public bool Happened { get; private set; }

    public void Arm()
    {
        Happened = false;
        _requestRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _decisionWritten = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void Reset()
    {
        _requestRead?.TrySetResult();
        _decisionWritten?.TrySetResult();
        _requestRead = null;
        _decisionWritten = null;
        Happened = false;
    }

    public async Task WriteDecision(Func<Task> write)
    {
        if (_requestRead is { } requestRead)
            await requestRead.Task.WaitAsync(Timeout);

        await write();
        _decisionWritten?.TrySetResult();
    }

    public async Task WriteWithdrawalRequest(Func<Task> write)
    {
        if (_decisionWritten is { Task.IsCompleted: false } decisionWritten)
        {
            _requestRead?.TrySetResult();
            await decisionWritten.Task.WaitAsync(Timeout);
            Happened = true;
        }

        await write();
    }
}
