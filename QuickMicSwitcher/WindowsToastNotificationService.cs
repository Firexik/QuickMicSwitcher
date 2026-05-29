using Microsoft.Toolkit.Uwp.Notifications;

namespace QuickMicSwitcher;

internal enum SwitchedDeviceKind
{
    Input,
    Output
}

internal sealed class WindowsToastNotificationService
{
    private const string SwitchToastTag = "active-device-switch";
    private const string SwitchToastGroup = "quickmic-switch";
    private readonly object _toastGate = new();

    public void ShowDeviceSwitched(SwitchedDeviceKind switchedDeviceKind, string deviceName)
    {
        var deviceLabel = switchedDeviceKind == SwitchedDeviceKind.Output ? "Output" : "Input";
        var safeDeviceName = string.IsNullOrWhiteSpace(deviceName) ? "Unknown device" : deviceName;
        var switchTitle = $"{deviceLabel} switched";
        AppLogger.Debug(
            nameof(WindowsToastNotificationService),
            $"Showing toast for switched {deviceLabel.ToLowerInvariant()} device: {safeDeviceName}");

        lock (_toastGate)
        {
            new ToastContentBuilder()
                .AddText(switchTitle)
                .AddText(safeDeviceName)
                .Show(toast =>
                {
                    toast.Tag = SwitchToastTag;
                    toast.Group = SwitchToastGroup;
                });
        }
    }
}
