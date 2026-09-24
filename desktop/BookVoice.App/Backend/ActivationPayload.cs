namespace BookVoice.App.Backend;

/// <summary>Pure parser for command-line activation payloads forwarded by AppInstance.</summary>
internal static class ActivationPayload
{
    public static string? FindBookPath(string arguments)
    {
        foreach (var argument in Tokenize(arguments))
        {
            if (argument.EndsWith(".bookvoice", StringComparison.OrdinalIgnoreCase)
                && File.Exists(argument))
            {
                return argument;
            }
        }
        return null;
    }

    internal static IReadOnlyList<string> Tokenize(string arguments)
    {
        var tokens = new List<string>();
        var token = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < arguments.Length; i++)
        {
            var c = arguments[i];
            if (c == '"')
            {
                quoted = !quoted;
            }
            else if (char.IsWhiteSpace(c) && !quoted)
            {
                if (token.Length > 0)
                {
                    tokens.Add(token.ToString());
                    token.Clear();
                }
            }
            else
            {
                token.Append(c);
            }
        }
        if (token.Length > 0)
        {
            tokens.Add(token.ToString());
        }
        return tokens;
    }
}
