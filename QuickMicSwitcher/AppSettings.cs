namespace QuickMicSwitcher;

internal sealed class AppSettings
{
    public string? MicAId { get; set; }
    public string? MicBId { get; set; }
    public string? OutputAId { get; set; }
    public string? OutputBId { get; set; }

    public int HotkeyModifiers { get; set; } = HotkeyMod.CTRL | HotkeyMod.ALT;
    public int HotkeyKey { get; set; } = (int)System.Windows.Forms.Keys.M;
    public int OutputHotkeyModifiers { get; set; } = HotkeyMod.CTRL | HotkeyMod.ALT;
    public int OutputHotkeyKey { get; set; } = (int)System.Windows.Forms.Keys.O;

    public bool StartWithWindows { get; set; } = false;
    public bool StartSilentlyWithWindows { get; set; } = false;
}
