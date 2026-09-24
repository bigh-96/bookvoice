namespace BookVoice.App.Backend;

/// <summary>Production predicate for .bookvoice command-line activations.</summary>
internal static class ActivationPayload
{
    public static string? FindBookPath(IEnumerable<string> arguments)
    {
        return arguments.FirstOrDefault(argument =>
            argument.EndsWith(".bookvoice", StringComparison.OrdinalIgnoreCase)
            && File.Exists(argument));
    }
}
