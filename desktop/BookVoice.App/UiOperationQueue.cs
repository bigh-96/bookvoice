namespace BookVoice.App;

/// <summary>Serializes async work on the captured UI context and keeps exceptions observed.</summary>
internal sealed class UiOperationQueue
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _shutdown = new();
    private long _latestGeneration;

    public CancellationToken Token => _shutdown.Token;

    public long BeginLatest() => Interlocked.Increment(ref _latestGeneration);

    public async Task RunAsync(Func<CancellationToken, Task> operation)
    {
        await _gate.WaitAsync(_shutdown.Token);
        try
        {
            await operation(_shutdown.Token);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RunLatestAsync(
        long generation,
        Func<CancellationToken, Task> operation)
    {
        await _gate.WaitAsync(_shutdown.Token);
        try
        {
            if (generation == Volatile.Read(ref _latestGeneration))
            {
                await operation(_shutdown.Token);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Cancel() => _shutdown.Cancel();
}
