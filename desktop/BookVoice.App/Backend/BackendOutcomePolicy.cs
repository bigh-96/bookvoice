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
        : publishedError ? BackendOutcome.Fatal
        : processExitedEarly ? BackendOutcome.Restartable
        : BackendOutcome.Restartable;


    public static bool RequiresCleanup(BackendOutcome outcome) => outcome == BackendOutcome.Fatal;
    public static bool CanRestart(int restartCount, int maxRestarts) => restartCount < maxRestarts;
}
