using Microsoft.Win32;
using System;
using System.Windows.Forms;

namespace QuickMicSwitcher;

internal static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "MicQuickSwitch";
    internal const string SilentStartupArgument = "--startup-silent";

    public static bool HasSilentStartupArgument(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return Array.Exists(args, IsSilentStartupArgument);
    }

    public static void SetEnabled(bool enabled, bool startSilently)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key == null)
        {
            AppLogger.Warning(nameof(StartupManager), "Unable to open Run registry key.");
            return;
        }

        if (enabled)
        {
            var startupCommand = BuildStartupCommand(startSilently);
            key.SetValue(AppName, startupCommand);
            AppLogger.Info(nameof(StartupManager), startSilently
                ? "Startup registration enabled (silent launch)."
                : "Startup registration enabled.");
        }
        else
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
            AppLogger.Info(nameof(StartupManager), "Startup registration disabled.");
        }
    }

    private static bool IsSilentStartupArgument(string arg)
    {
        return string.Equals(arg, SilentStartupArgument, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildStartupCommand(bool startSilently)
    {
        var executablePath = Application.ExecutablePath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return executablePath;
        }

        var quotedPath = $"\"{executablePath}\"";
        return startSilently ? $"{quotedPath} {SilentStartupArgument}" : quotedPath;
    }
}
