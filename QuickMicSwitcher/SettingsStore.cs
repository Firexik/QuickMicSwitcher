using QuickMicSwitcher;
using System;
using System.IO;
using System.Text.Json;

namespace QuickMicSwitcher;

internal sealed class SettingsStore
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MicQuickSwitch");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public AppSettings Load()
    {
        Directory.CreateDirectory(Dir);
        if (!File.Exists(FilePath)) return new AppSettings();

        var json = File.ReadAllText(FilePath);
        return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Dir);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath, json);
    }
}
