namespace QuickMicSwitcher;

internal sealed class AppSettings
{
    public string? MicAId { get; set; }
    public string? MicBId { get; set; }

    public int HotkeyModifiers { get; set; } = HotkeyMod.CTRL | HotkeyMod.ALT;
    public int HotkeyKey { get; set; } = (int)System.Windows.Forms.Keys.M;

    public bool StartWithWindows { get; set; } = false;
}