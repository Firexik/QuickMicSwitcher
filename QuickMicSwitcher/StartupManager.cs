using Microsoft.Win32;
using System.Windows.Forms;

namespace QuickMicSwitcher;

internal static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "MicQuickSwitch";

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key == null)
        {
            AppLogger.Warning(nameof(StartupManager), "Unable to open Run registry key.");
            return;
        }

        if (enabled)
        {
            key.SetValue(AppName, Application.ExecutablePath);
            AppLogger.Info(nameof(StartupManager), "Startup registration enabled.");
        }
        else
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
            AppLogger.Info(nameof(StartupManager), "Startup registration disabled.");
        }
    }
}
