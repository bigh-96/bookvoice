namespace BookVoice.App.Backend;

/// <summary>Decides whether BookVoice may remove the user's extension choice.</summary>
internal static class FileAssociationPolicy
{
    public const string ProgId = "BookVoice.PreparedBook";

    public static bool ShouldRemoveExtension(string? currentProgId) =>
        string.Equals(currentProgId, ProgId, StringComparison.OrdinalIgnoreCase);
}
