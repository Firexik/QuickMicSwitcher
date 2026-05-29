using System;
using System.IO;
using System.Text.Json;

namespace QuickMicSwitcher;

internal sealed class SettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    public AppSettings Load()
    {
        AppPaths.EnsureAppDataDirectory();

        if (!File.Exists(AppPaths.SettingsFilePath))
        {
            AppLogger.Info(nameof(SettingsStore), $"Configuration file not found, using defaults: {AppPaths.SettingsFilePath}");
            return new AppSettings();
        }

        return LoadFromFile(AppPaths.SettingsFilePath);
    }

    public void Save(AppSettings settings)
    {
        SaveToFile(settings, AppPaths.SettingsFilePath);
    }

    public AppSettings LoadFromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Configuration file was not found.", path);
        }

        var json = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidDataException("Configuration file is empty.");
        }

        var settings = JsonSerializer.Deserialize<AppSettings>(json);
        if (settings is null)
        {
            throw new InvalidDataException("Configuration file does not contain valid settings data.");
        }

        NormalizeSettings(settings);
        AppLogger.Debug(nameof(SettingsStore), $"Configuration loaded from: {path}");
        return settings;
    }

    public void SaveToFile(AppSettings settings, string path)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        NormalizeSettings(settings);

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        File.WriteAllText(path, json);
        AppLogger.Debug(nameof(SettingsStore), $"Configuration saved to: {path}");
    }

    private static void NormalizeSettings(AppSettings settings)
    {
        if (settings.HotkeyKey <= 0)
        {
            settings.HotkeyKey = (int)System.Windows.Forms.Keys.M;
        }

        if (settings.OutputHotkeyKey <= 0)
        {
            settings.OutputHotkeyKey = (int)System.Windows.Forms.Keys.O;
        }

        settings.HotkeyModifiers = NormalizeModifiers(settings.HotkeyModifiers, HotkeyMod.CTRL | HotkeyMod.ALT);
        settings.OutputHotkeyModifiers = NormalizeModifiers(settings.OutputHotkeyModifiers, HotkeyMod.CTRL | HotkeyMod.ALT);

        if (!settings.StartWithWindows)
        {
            settings.StartSilentlyWithWindows = false;
        }
    }

    private static int NormalizeModifiers(int value, int fallback)
    {
        var allowedMask = HotkeyMod.ALT | HotkeyMod.CTRL | HotkeyMod.SHIFT | HotkeyMod.WIN;
        var sanitized = value & allowedMask;
        return sanitized == 0 ? fallback : sanitized;
    }
}
