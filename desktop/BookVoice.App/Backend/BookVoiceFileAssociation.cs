using Microsoft.Win32;

namespace BookVoice.App.Backend;

/// <summary>
/// Per-user .bookvoice file association (HKCU\Software\Classes), so the
/// portable payload can take double-clicked prepared books without an MSI.
/// Opt-in via BookVoice.exe --register-bookvoice; --unregister-bookvoice
/// removes it.
/// </summary>
internal static class BookVoiceFileAssociation
{
    private const string ProgId = FileAssociationPolicy.ProgId;

    public static string Apply(bool register)
    {
        try
        {
            var exe = Environment.ProcessPath
                ?? Path.Combine(AppContext.BaseDirectory, "BookVoice.exe");
            if (register)
            {
                using (var progId = Registry.CurrentUser.CreateSubKey($"Software\\Classes\\{ProgId}"))
                {
                    progId.SetValue(null, "BookVoice prepared book");
                    using var icon = progId.CreateSubKey("DefaultIcon");
                    // Audit finding C-10: write a RELATIVE icon path
                    // (Explorer resolves it against the ProgId's
                    // application directory). The previous code wrote
                    // the absolute install path, which broke icons after
                    // a portable move even though the comment claimed
                    // it was relative. The relative form is
                    // "Assets\\bookvoice.ico,0".
                    icon.SetValue(null, "Assets\\bookvoice.ico,0");
                    using var command = progId.CreateSubKey("shell\\open\\command");
                    command.SetValue(null, $"\"{exe}\" \"%1\"");
                }
                using var extension = Registry.CurrentUser.CreateSubKey("Software\\Classes\\.bookvoice");
                extension.SetValue(null, ProgId);
                return "BookVoice now opens .bookvoice files on double-click (for this user).";
            }
            var extensionKeyPath = "Software\\Classes\\.bookvoice";
            string? currentProgId = null;
            using (var extension = Registry.CurrentUser.OpenSubKey(extensionKeyPath, writable: false))
            {
                currentProgId = extension?.GetValue(null) as string;
            }
            Registry.CurrentUser.DeleteSubKeyTree($"Software\\Classes\\{ProgId}", throwOnMissingSubKey: false);
            if (FileAssociationPolicy.ShouldRemoveExtension(currentProgId))
            {
                Registry.CurrentUser.DeleteSubKeyTree(extensionKeyPath, throwOnMissingSubKey: false);
                return "The .bookvoice file association was removed for this user.";
            }
            if (currentProgId is not null)
            {
                return $"BookVoice removed its file handler; .bookvoice remains assigned to {currentProgId}.";
            }
            return "BookVoice removed its file handler; no .bookvoice default was registered.";
        }
        catch (Exception ex)
        {
            return $"The file association could not be changed:{Environment.NewLine}{ex.Message}";
        }
    }
}
