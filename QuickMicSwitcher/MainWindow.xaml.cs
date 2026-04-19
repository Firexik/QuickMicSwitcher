using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Forms = System.Windows.Forms;

namespace QuickMicSwitcher;

public partial class MainWindow
{
    private enum MainSection
    {
        Home,
        Switcher
    }

    private const int HotkeyId = 0xBEEF;

    private readonly AudioDeviceService _audio = new();
    private readonly SettingsStore _store = new();
    private readonly WindowsToastNotificationService _notifications = new();

    private AppSettings _settings = new();

    private System.Drawing.Icon? _appIcon;

    private HwndSource? _hwndSource;
    private IntPtr _windowHandle;

    private bool _allowExit;

    public MainWindow()
    {
        SystemThemeWatcher.Watch(this, WindowBackdropType.Mica, updateAccents: true);

        InitializeComponent();

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        StateChanged += OnWindowStateChanged;
        Closing += OnWindowClosing;

        MicAComboBox.SelectionChanged += (_, _) => SyncMicSelectionFromUi();
        MicBComboBox.SelectionChanged += (_, _) => SyncMicSelectionFromUi();

        StartWithWindowsToggle.Checked += StartWithWindowsToggle_OnChanged;
        StartWithWindowsToggle.Unchecked += StartWithWindowsToggle_OnChanged;

        _appIcon = LoadApplicationIcon();
        ApplyWindowIcon();
        ShowSection(MainSection.Home);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _windowHandle = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(_windowHandle);
        _hwndSource?.AddHook(WindowProcedure);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Init();
    }

    private void Init()
    {
        try
        {
            _settings = _store.Load();
            RefreshDevices();
            ApplySettingsToUi();
            ApplyStartupSetting();
            RegisterHotkeyFromSettings();
            UpdateCurrentDefaultLabel();
            UpdateHomeSummary();

            SetStatus("Ready. App is running in tray and listening for hotkey.", InfoBarSeverity.Informational);
        }
        catch (Exception ex)
        {
            SetStatus($"Initialization failed: {ex.Message}", InfoBarSeverity.Error);
        }
    }

    private static System.Drawing.Icon LoadApplicationIcon()
    {
        try
        {
            var copiedIconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
            if (File.Exists(copiedIconPath))
            {
                return new System.Drawing.Icon(copiedIconPath);
            }

            if (!string.IsNullOrWhiteSpace(Environment.ProcessPath))
            {
                using var processIcon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath);
                if (processIcon != null)
                {
                    return (System.Drawing.Icon)processIcon.Clone();
                }
            }
        }
        catch
        {
            // Fall back to the default system icon if custom icon loading fails.
        }

        return (System.Drawing.Icon)SystemIcons.Application.Clone();
    }

    private void ApplyWindowIcon()
    {
        if (_appIcon == null)
        {
            return;
        }

        var iconSource = Imaging.CreateBitmapSourceFromHIcon(
            _appIcon.Handle,
            Int32Rect.Empty,
            BitmapSizeOptions.FromEmptyOptions());

        iconSource.Freeze();
        Icon = iconSource;
        AppNotifyIcon.Icon = iconSource;
        WindowTitleBar.Icon = new ImageIcon
        {
            Source = iconSource
        };
    }

    private void RefreshDevices()
    {
        IReadOnlyList<AudioDeviceInfo> devices;

        try
        {
            devices = _audio.GetCaptureDevices();
        }
        catch (Exception ex)
        {
            SetStatus($"Failed to read microphones: {ex.Message}", InfoBarSeverity.Error);
            return;
        }

        MicAComboBox.ItemsSource = devices;
        MicBComboBox.ItemsSource = devices.ToList();

        if (!string.IsNullOrWhiteSpace(_settings.MicAId) && devices.Any(d => d.Id == _settings.MicAId))
        {
            MicAComboBox.SelectedValue = _settings.MicAId;
        }

        if (!string.IsNullOrWhiteSpace(_settings.MicBId) && devices.Any(d => d.Id == _settings.MicBId))
        {
            MicBComboBox.SelectedValue = _settings.MicBId;
        }

        SyncMicSelectionFromUi();

        UpdateCurrentDefaultLabel(devices);
        UpdateHomeSummary(devices);

        if (devices.Count == 0)
        {
            SetStatus("No active microphone found. Connect one and refresh.", InfoBarSeverity.Warning);
            return;
        }

        SetStatus($"Loaded {devices.Count} input devices.", InfoBarSeverity.Informational);
    }

    private void ApplySettingsToUi()
    {
        StartWithWindowsToggle.IsChecked = _settings.StartWithWindows;
        HotkeyTextBox.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        UpdateHomeSummary();
    }

    private void SaveSettings()
    {
        _settings.MicAId = ResolveSelectedMicId(MicAComboBox);
        _settings.MicBId = ResolveSelectedMicId(MicBComboBox);
        _settings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;

        _store.Save(_settings);
        ApplyStartupSetting();
        UpdateHomeSummary();

        if (RegisterHotkeyFromSettings())
        {
            SetStatus("Settings saved.", InfoBarSeverity.Success);
        }
    }

    private void ApplyStartupSetting()
    {
        StartupManager.SetEnabled(_settings.StartWithWindows);
    }

    private bool RegisterHotkeyFromSettings()
    {
        if (_windowHandle == IntPtr.Zero)
        {
            return false;
        }

        NativeHotkey.UnregisterHotKey(_windowHandle, HotkeyId);

        var registered = NativeHotkey.RegisterHotKey(_windowHandle, HotkeyId, _settings.HotkeyModifiers, _settings.HotkeyKey);
        if (registered)
        {
            return true;
        }

        var errorCode = Marshal.GetLastWin32Error();
        var message = $"Hotkey registration failed (Win32: {errorCode}). Choose another shortcut.";

        SetStatus(message, InfoBarSeverity.Warning);

        return false;
    }

    private IntPtr WindowProcedure(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeHotkey.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            ToggleMic();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ToggleMic()
    {
        SyncMicSelectionFromUi();

        if (string.IsNullOrWhiteSpace(_settings.MicAId) || string.IsNullOrWhiteSpace(_settings.MicBId))
        {
            const string warning = "Please select both Mic A and Mic B first.";
            SetStatus(warning, InfoBarSeverity.Warning);
            return;
        }

        if (_settings.MicAId == _settings.MicBId)
        {
            const string warning = "Mic A and Mic B must be different devices.";
            SetStatus(warning, InfoBarSeverity.Warning);
            return;
        }

        IReadOnlyList<AudioDeviceInfo> devices;
        try
        {
            devices = _audio.GetCaptureDevices();
        }
        catch (Exception ex)
        {
            var errorMessage = $"Cannot read microphone list: {ex.Message}";
            SetStatus(errorMessage, InfoBarSeverity.Error);
            return;
        }

        var micAExists = devices.Any(d => d.Id == _settings.MicAId);
        var micBExists = devices.Any(d => d.Id == _settings.MicBId);

        if (!micAExists || !micBExists)
        {
            const string warning = "Selected mic is no longer available. Refresh devices and choose again.";
            SetStatus(warning, InfoBarSeverity.Warning);
            return;
        }

        var current = _audio.GetDefaultCaptureDeviceId();
        var target = current == _settings.MicAId ? _settings.MicBId : _settings.MicAId;

        if (string.IsNullOrWhiteSpace(target))
        {
            const string warning = "Target microphone is not set.";
            SetStatus(warning, InfoBarSeverity.Warning);
            return;
        }

        try
        {
            _audio.SetDefaultCaptureDevice(target);

            var targetName = devices.FirstOrDefault(d => d.Id == target)?.Name ?? "Unknown device";

            UpdateCurrentDefaultLabel(devices);
            UpdateHomeSummary(devices);

            var successMessage = $"Switched to: {targetName}";

            if (TryShowSwitchNotification(targetName, out var notificationError))
            {
                SetStatus(successMessage, InfoBarSeverity.Success);
            }
            else
            {
                SetStatus($"{successMessage}. Notification failed: {notificationError}", InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex)
        {
            var errorMessage = $"Switch failed: {ex.Message}";
            SetStatus(errorMessage, InfoBarSeverity.Error);
        }
    }

    private void UpdateCurrentDefaultLabel(IReadOnlyList<AudioDeviceInfo>? knownDevices = null)
    {
        var devices = knownDevices ?? _audio.GetCaptureDevices();
        var currentId = _audio.GetDefaultCaptureDeviceId();
        var currentName = devices.FirstOrDefault(d => d.Id == currentId)?.Name ?? "Unknown";

        var text = $"Current default microphone: {currentName}";
        CurrentDefaultText.Text = text;
        HomeCurrentDefaultText.Text = text;
    }

    private void UpdateHomeSummary(IReadOnlyList<AudioDeviceInfo>? knownDevices = null)
    {
        var micAText = GetSelectedMicName(MicAComboBox, _settings.MicAId, knownDevices);
        var micBText = GetSelectedMicName(MicBComboBox, _settings.MicBId, knownDevices);

        HomeMicPairText.Text = $"Mic pair: {micAText} -> {micBText}";
        HomeHotkeySummaryText.Text = $"Hotkey: {FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey)}";
        HomeStartupSummaryText.Text = $"Run on startup: {(_settings.StartWithWindows ? "On" : "Off")}";
    }

    private string GetSelectedMicName(System.Windows.Controls.ComboBox comboBox, string? configuredId, IReadOnlyList<AudioDeviceInfo>? knownDevices)
    {
        if (comboBox.SelectedItem is AudioDeviceInfo selectedDevice && !string.IsNullOrWhiteSpace(selectedDevice.Name))
        {
            return selectedDevice.Name;
        }

        return ResolveDeviceName(configuredId, knownDevices);
    }

    private static string ResolveDeviceName(string? deviceId, IReadOnlyList<AudioDeviceInfo>? knownDevices)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return "Not selected";
        }

        var deviceName = knownDevices?.FirstOrDefault(d => d.Id == deviceId)?.Name;
        return string.IsNullOrWhiteSpace(deviceName) ? "Missing device" : deviceName;
    }

    private void ShowSection(MainSection section)
    {
        var showHome = section == MainSection.Home;

        HomePagePanel.Visibility = showHome ? Visibility.Visible : Visibility.Collapsed;
        SwitcherPagePanel.Visibility = showHome ? Visibility.Collapsed : Visibility.Visible;

        HomeNavButton.Appearance = showHome ? ControlAppearance.Primary : ControlAppearance.Secondary;
        SwitcherNavButton.Appearance = showHome ? ControlAppearance.Secondary : ControlAppearance.Primary;

        WindowSubtitleText.Text = showHome ? "Home dashboard" : "Microphone switcher settings";
    }

    private void ShowSettingsWindow()
    {
        ShowSection(MainSection.Switcher);

        Show();

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void CaptureHotkey()
    {
        var captureWindow = new HotkeyCaptureWindow
        {
            Owner = this
        };

        var result = captureWindow.ShowDialog();
        if (result != true)
        {
            return;
        }

        _settings.HotkeyModifiers = captureWindow.Modifiers;
        _settings.HotkeyKey = captureWindow.Key;

        HotkeyTextBox.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        UpdateHomeSummary();

        if (RegisterHotkeyFromSettings())
        {
            SetStatus($"Captured hotkey: {HotkeyTextBox.Text}", InfoBarSeverity.Informational);
        }
    }

    private static string FormatHotkey(int mods, int key)
    {
        if (key <= 0)
        {
            return "Not set";
        }

        var parts = new List<string>(4);

        if ((mods & HotkeyMod.CTRL) != 0)
        {
            parts.Add("Ctrl");
        }

        if ((mods & HotkeyMod.ALT) != 0)
        {
            parts.Add("Alt");
        }

        if ((mods & HotkeyMod.SHIFT) != 0)
        {
            parts.Add("Shift");
        }

        if ((mods & HotkeyMod.WIN) != 0)
        {
            parts.Add("Win");
        }

        parts.Add(((Forms.Keys)key).ToString());
        return string.Join("+", parts);
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
        {
            return;
        }

        Hide();
        SetStatus("Window hidden to tray.", InfoBarSeverity.Informational);
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_allowExit)
        {
            e.Cancel = true;
            Hide();
            SetStatus("Window hidden. Use tray icon to reopen.", InfoBarSeverity.Informational);
            return;
        }

        CleanupResources();
    }

    private void ExitApplication()
    {
        _allowExit = true;
        Close();
    }

    private void CleanupResources()
    {
        if (_windowHandle != IntPtr.Zero)
        {
            NativeHotkey.UnregisterHotKey(_windowHandle, HotkeyId);
        }

        if (_hwndSource != null)
        {
            _hwndSource.RemoveHook(WindowProcedure);
            _hwndSource = null;
        }

        AppNotifyIcon.Dispose();

        if (_appIcon != null)
        {
            _appIcon.Dispose();
            _appIcon = null;
        }
    }

    private void SetStatus(string message, InfoBarSeverity severity)
    {
        StatusInfoBar.Title = "Status";
        StatusInfoBar.Message = message;
        StatusInfoBar.Severity = severity;
        StatusInfoBar.IsOpen = true;
    }

    private bool TryShowSwitchNotification(string targetName, out string errorMessage)
    {
        try
        {
            _notifications.ShowDeviceSwitched(targetName);
            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message;
            return false;
        }
    }

    private void SyncMicSelectionFromUi()
    {
        _settings.MicAId = ResolveSelectedMicId(MicAComboBox);
        _settings.MicBId = ResolveSelectedMicId(MicBComboBox);
        UpdateHomeSummary();
    }

    private static string? ResolveSelectedMicId(System.Windows.Controls.ComboBox comboBox)
    {
        if (comboBox.SelectedValue is string selectedValue && !string.IsNullOrWhiteSpace(selectedValue))
        {
            return selectedValue;
        }

        return comboBox.SelectedItem is AudioDeviceInfo device ? device.Id : null;
    }

    private void StartWithWindowsToggle_OnChanged(object sender, RoutedEventArgs e)
    {
        _settings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;
        UpdateHomeSummary();
    }

    private void HomeNavButton_OnClick(object sender, RoutedEventArgs e)
    {
        ShowSection(MainSection.Home);
    }

    private void SwitcherNavButton_OnClick(object sender, RoutedEventArgs e)
    {
        ShowSection(MainSection.Switcher);
    }

    private void HomeSwitchNowButton_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleMic();
    }

    private void RefreshDevicesButton_OnClick(object sender, RoutedEventArgs e)
    {
        RefreshDevices();
    }

    private void SwitchNowButton_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleMic();
    }

    private void CaptureHotkeyButton_OnClick(object sender, RoutedEventArgs e)
    {
        CaptureHotkey();
    }

    private void SaveSettingsButton_OnClick(object sender, RoutedEventArgs e)
    {
        SaveSettings();
    }

    private void AppNotifyIcon_OnLeftDoubleClick(object sender, RoutedEventArgs e)
    {
        ShowSettingsWindow();
    }

    private void TrayOpenSettingsMenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        ShowSettingsWindow();
    }

    private void TraySwitchNowMenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleMic();
    }

    private void TrayExitMenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        ExitApplication();
    }
}
