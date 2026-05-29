using System;
using System.IO;

namespace QuickMicSwitcher;

internal static class AppPaths
{
    public static string AppDataDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MicQuickSwitch");

    public static string SettingsFilePath { get; } = Path.Combine(AppDataDirectory, "settings.json");

    public static string LogFilePath { get; } = Path.Combine(AppDataDirectory, "quickmicswitcher-log.txt");

    public static void EnsureAppDataDirectory()
    {
        Directory.CreateDirectory(AppDataDirectory);
    }
}
