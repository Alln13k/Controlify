using System.Runtime.Versioning;

namespace Controlify.Agent.Platform;

/// <summary>"Start with Windows" via a shortcut in the user's Startup folder (no registry, no admin).</summary>
[SupportedOSPlatform("windows")]
internal static class StartupShortcut
{
    private static string ShortcutPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Controlify.lnk");

    public static bool IsEnabled => File.Exists(ShortcutPath);

    public static void Set(bool enabled)
    {
        if (!enabled)
        {
            File.Delete(ShortcutPath);
            return;
        }

        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Unknown executable path.");
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            dynamic link = shell.CreateShortcut(ShortcutPath);
            link.TargetPath = exe;
            link.WorkingDirectory = Path.GetDirectoryName(exe);
            link.Description = "Controlify Agent";
            link.Save();
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);
        }
    }
}
