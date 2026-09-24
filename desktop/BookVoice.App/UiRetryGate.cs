namespace BookVoice.App;

/// <summary>Prevents duplicate asynchronous backend replacement attempts.</summary>
internal sealed class UiRetryGate
{
    private int _inProgress;

    public bool TryBegin() => Interlocked.Exchange(ref _inProgress, 1) == 0;

    public void End() => Interlocked.Exchange(ref _inProgress, 0);
}
