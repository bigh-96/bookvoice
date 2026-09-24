namespace BookVoice.App.Backend;

internal enum BackendOutcome
{
    Ready,
    Restartable,
    Fatal,
}

internal static class BackendOutcomePolicy
{
    public static BackendOutcome Classify(bool processExitedEarly, bool publishedError, bool ready) =>
        ready ? BackendOutcome.Ready
        : processExitedEarly ? BackendOutcome.Restartable
        : publishedError ? BackendOutcome.Fatal
        : BackendOutcome.Restartable;

    public static bool CanRestart(int restartCount, int maxRestarts) => restartCount < maxRestarts;
}
