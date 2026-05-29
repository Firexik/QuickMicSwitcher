using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QuickMicSwitcher;

internal static class StartMenuShortcutManager
{
    private const string ShortcutName = "QuickMicSwitcher";
    private const string ShortcutFileName = $"{ShortcutName}.lnk";
    private const string ShortcutDescription = "Quickly switch microphones and output devices.";

    public static void EnsureShortcutExists()
    {
        try
        {
            if (HasAnyKnownShortcut())
            {
                AppLogger.Debug(nameof(StartMenuShortcutManager), "Start Menu shortcut already exists.");
                return;
            }

            var executablePath = Application.ExecutablePath;
            if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            {
                AppLogger.Warning(
                    nameof(StartMenuShortcutManager),
                    "Skipping Start Menu shortcut registration because executable path is unavailable.");
                return;
            }

            var programsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            if (string.IsNullOrWhiteSpace(programsDirectory))
            {
                AppLogger.Warning(
                    nameof(StartMenuShortcutManager),
                    "Skipping Start Menu shortcut registration because Programs folder path is unavailable.");
                return;
            }

            Directory.CreateDirectory(programsDirectory);

            var shortcutPath = Path.Combine(programsDirectory, ShortcutFileName);
            CreateShortcut(shortcutPath, executablePath);

            AppLogger.Info(nameof(StartMenuShortcutManager), $"Start Menu shortcut ensured at '{shortcutPath}'.");
        }
        catch (Exception ex)
        {
            AppLogger.Warning(nameof(StartMenuShortcutManager), $"Failed to ensure Start Menu shortcut: {ex.Message}");
        }
    }

    private static bool HasAnyKnownShortcut()
    {
        foreach (var path in GetKnownShortcutPaths())
        {
            if (File.Exists(path))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<string> GetKnownShortcutPaths()
    {
        var programsDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var userPrograms = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        if (!string.IsNullOrWhiteSpace(userPrograms))
        {
            programsDirectories.Add(userPrograms);
        }

        var commonPrograms = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
        if (!string.IsNullOrWhiteSpace(commonPrograms))
        {
            programsDirectories.Add(commonPrograms);
        }

        foreach (var programsDirectory in programsDirectories)
        {
            yield return Path.Combine(programsDirectory, ShortcutFileName);
            yield return Path.Combine(programsDirectory, ShortcutName, ShortcutFileName);
        }
    }

    private static void CreateShortcut(string shortcutPath, string executablePath)
    {
        object? shell = null;
        object? shortcut = null;

        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                throw new InvalidOperationException("WScript.Shell COM type is unavailable.");
            }

            shell = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException("Failed to create WScript.Shell COM instance.");

            shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                binder: null,
                target: shell,
                args: new object[] { shortcutPath });

            if (shortcut == null)
            {
                throw new InvalidOperationException($"Unable to create shortcut object for '{shortcutPath}'.");
            }

            SetComProperty(shortcut, "TargetPath", executablePath);
            SetComProperty(shortcut, "WorkingDirectory", Path.GetDirectoryName(executablePath) ?? string.Empty);
            SetComProperty(shortcut, "Description", ShortcutDescription);
            SetComProperty(shortcut, "IconLocation", $"{executablePath},0");
            InvokeComMethod(shortcut, "Save");
        }
        finally
        {
            ReleaseComObject(shortcut);
            ReleaseComObject(shell);
        }
    }

    private static void SetComProperty(object comObject, string propertyName, object? value)
    {
        comObject.GetType().InvokeMember(
            propertyName,
            BindingFlags.SetProperty,
            binder: null,
            target: comObject,
            args: new[] { value });
    }

    private static void InvokeComMethod(object comObject, string methodName)
    {
        comObject.GetType().InvokeMember(
            methodName,
            BindingFlags.InvokeMethod,
            binder: null,
            target: comObject,
            args: null);
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.FinalReleaseComObject(value);
        }
    }
}
