using Microsoft.Toolkit.Uwp.Notifications;

namespace QuickMicSwitcher;

internal sealed class WindowsToastNotificationService
{
    private const string AppName = "Quick Mic Switcher";

    public void ShowDeviceSwitched(string deviceName)
    {
        var safeDeviceName = string.IsNullOrWhiteSpace(deviceName) ? "Unknown device" : deviceName;
        AppLogger.Debug(nameof(WindowsToastNotificationService), $"Showing toast for switched device: {safeDeviceName}");

        new ToastContentBuilder()
            .AddText(AppName)
            .AddText($"Microphone switched to: {safeDeviceName}")
            .Show();
    }
}
