using System.Windows;
using Input = System.Windows.Input;

namespace QuickMicSwitcher;

public partial class HotkeyCaptureWindow
{
    public int Modifiers { get; private set; }

    public int Key { get; private set; }

    public HotkeyCaptureWindow()
    {
        InitializeComponent();
        AppLogger.Debug(nameof(HotkeyCaptureWindow), "Hotkey capture window opened.");
    }

    private void HotkeyCaptureWindow_OnKeyDown(object sender, Input.KeyEventArgs e)
    {
        e.Handled = true;

        var key = e.Key == Input.Key.System ? e.SystemKey : e.Key;

        if (key == Input.Key.Escape)
        {
            AppLogger.Info(nameof(HotkeyCaptureWindow), "Hotkey capture canceled with Escape.");
            DialogResult = false;
            Close();
            return;
        }

        if (key is Input.Key.LeftCtrl or Input.Key.RightCtrl or Input.Key.LeftShift or Input.Key.RightShift or Input.Key.LeftAlt or Input.Key.RightAlt or Input.Key.LWin or Input.Key.RWin)
        {
            return;
        }

        var mods = 0;
        if ((Input.Keyboard.Modifiers & Input.ModifierKeys.Control) != 0)
        {
            mods |= HotkeyMod.CTRL;
        }

        if ((Input.Keyboard.Modifiers & Input.ModifierKeys.Alt) != 0)
        {
            mods |= HotkeyMod.ALT;
        }

        if ((Input.Keyboard.Modifiers & Input.ModifierKeys.Shift) != 0)
        {
            mods |= HotkeyMod.SHIFT;
        }

        if ((Input.Keyboard.Modifiers & Input.ModifierKeys.Windows) != 0)
        {
            mods |= HotkeyMod.WIN;
        }

        var virtualKey = Input.KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey <= 0)
        {
            return;
        }

        Modifiers = mods;
        Key = virtualKey;
        AppLogger.Info(nameof(HotkeyCaptureWindow), $"Hotkey captured: modifiers={Modifiers}, key={Key}");

        DialogResult = true;
        Close();
    }

    private void CancelButton_OnClick(object sender, RoutedEventArgs e)
    {
        AppLogger.Info(nameof(HotkeyCaptureWindow), "Hotkey capture canceled from button.");
        DialogResult = false;
        Close();
    }
}
