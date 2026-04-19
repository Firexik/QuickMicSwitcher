using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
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
        Switcher,
        Placeholder,
        About
    }

    private const int HotkeyId = 0xBEEF;
    private const string ReleasesPageUrl = "https://github.com/Firexik/QuickMicSwitcher/releases";
    private const string LatestReleasePageUrl = "https://github.com/Firexik/QuickMicSwitcher/releases/latest";
    private static readonly System.Windows.Media.Brush SidebarAboutActiveBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(53, 56, 61));

    private static readonly System.Windows.Media.Brush SidebarAboutInactiveBrush = System.Windows.Media.Brushes.Transparent;

    private readonly AudioDeviceService _audio = new();
    private readonly SettingsStore _store = new();
    private readonly WindowsToastNotificationService _notifications = new();

    private AppSettings _settings = new();
    private System.Drawing.Icon? _appIcon;

    private HwndSource? _hwndSource;
    private IntPtr _windowHandle;

    private MainSection _currentSection = MainSection.Home;
    private bool _allowExit;
    private DateTime _lastDashboardCheck = DateTime.Now;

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

        SelectSidebarTag("home");
        ShowSection(MainSection.Home);
    }

    private static System.Windows.Media.Brush CreateFrozenBrush(System.Windows.Media.Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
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
            HomeVersionText.Text = GetDisplayVersion();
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

    private static string GetDisplayVersion()
    {
        var version = typeof(MainWindow).Assembly.GetName().Version;
        if (version is null)
        {
            return "v1.0.0";
        }

        var patch = version.Build < 0 ? 0 : version.Build;
        return $"v{version.Major}.{version.Minor}.{patch}";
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
            // Fall back to default system icon.
        }

        return (System.Drawing.Icon)System.Drawing.SystemIcons.Application.Clone();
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
        WindowTitleBar.Icon = new ImageIcon { Source = iconSource };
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
            HomeDeviceCountText.Text = "Device list unavailable";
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

        _lastDashboardCheck = DateTime.Now;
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
        _lastDashboardCheck = DateTime.Now;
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
        SetStatus($"Hotkey registration failed (Win32: {errorCode}). Choose another shortcut.", InfoBarSeverity.Warning);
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
            SetStatus("Please select both Mic A and Mic B first.", InfoBarSeverity.Warning);
            return;
        }

        if (_settings.MicAId == _settings.MicBId)
        {
            SetStatus("Mic A and Mic B must be different devices.", InfoBarSeverity.Warning);
            return;
        }

        IReadOnlyList<AudioDeviceInfo> devices;
        try
        {
            devices = _audio.GetCaptureDevices();
        }
        catch (Exception ex)
        {
            SetStatus($"Cannot read microphone list: {ex.Message}", InfoBarSeverity.Error);
            return;
        }

        var micAExists = devices.Any(d => d.Id == _settings.MicAId);
        var micBExists = devices.Any(d => d.Id == _settings.MicBId);

        if (!micAExists || !micBExists)
        {
            SetStatus("Selected mic is no longer available. Refresh devices and choose again.", InfoBarSeverity.Warning);
            return;
        }

        var current = _audio.GetDefaultCaptureDeviceId();
        var target = current == _settings.MicAId ? _settings.MicBId : _settings.MicAId;

        if (string.IsNullOrWhiteSpace(target))
        {
            SetStatus("Target microphone is not set.", InfoBarSeverity.Warning);
            return;
        }

        try
        {
            _audio.SetDefaultCaptureDevice(target);

            var targetName = devices.FirstOrDefault(d => d.Id == target)?.Name ?? "Unknown device";

            _lastDashboardCheck = DateTime.Now;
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
            SetStatus($"Switch failed: {ex.Message}", InfoBarSeverity.Error);
        }
    }

    private void UpdateCurrentDefaultLabel(IReadOnlyList<AudioDeviceInfo>? knownDevices = null)
    {
        var devices = knownDevices ?? _audio.GetCaptureDevices();
        var currentId = _audio.GetDefaultCaptureDeviceId();
        var currentName = devices.FirstOrDefault(d => d.Id == currentId)?.Name ?? "Unknown";

        CurrentDefaultText.Text = $"Current default microphone: {currentName}";
        HomeCurrentDefaultText.Text = currentName;
    }

    private void UpdateHomeSummary(IReadOnlyList<AudioDeviceInfo>? knownDevices = null)
    {
        var micAText = GetSelectedMicName(MicAComboBox, _settings.MicAId, knownDevices);
        var micBText = GetSelectedMicName(MicBComboBox, _settings.MicBId, knownDevices);

        HomeMicPairText.Text = $"{micAText} / {micBText}";
        HomeHotkeySummaryText.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        HomeStartupSummaryText.Text = _settings.StartWithWindows ? "Enabled" : "Disabled";
        HomeLastCheckedText.Text = $"Last checked: {_lastDashboardCheck:dd.MM.yyyy H:mm:ss}";

        if (knownDevices != null)
        {
            HomeDeviceCountText.Text = $"{knownDevices.Count} devices detected";
            return;
        }

        try
        {
            HomeDeviceCountText.Text = $"{_audio.GetCaptureDevices().Count} devices detected";
        }
        catch
        {
            HomeDeviceCountText.Text = "Device list unavailable";
        }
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
        _currentSection = section;

        HomePagePanel.Visibility = section == MainSection.Home ? Visibility.Visible : Visibility.Collapsed;
        SwitcherPagePanel.Visibility = section == MainSection.Switcher ? Visibility.Visible : Visibility.Collapsed;
        PlaceholderPagePanel.Visibility = section == MainSection.Placeholder ? Visibility.Visible : Visibility.Collapsed;
        AboutPagePanel.Visibility = section == MainSection.About ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ShowSwitcherTab(string tag)
    {
        ShowSection(MainSection.Switcher);

        if (SwitcherTabControl.Items.Count == 0)
        {
            return;
        }

        SwitcherTabControl.SelectedIndex = tag.ToLowerInvariant() switch
        {
            "output" => 1,
            "system" => 2,
            _ => 0
        };
    }

    private void ShowSettingsWindow()
    {
        SelectSidebarTag("system");
        Show();

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void ShowPlaceholderPage(string tag)
    {
        var title = GetSidebarTagTitle(tag);
        PlaceholderTitleText.Text = title;
        PlaceholderSubtitleText.Text = $"The module \"{title}\" is planned for a future release.";
        ShowSection(MainSection.Placeholder);
    }

    private static string GetSidebarTagTitle(string tag)
    {
        return tag switch
        {
            "home" => "Home",
            "media" => "Input changer",
            "input" => "Input changer",
            "widget" => "Output changer",
            "output" => "Output changer",
            "nextup" => "Next Up Flyout",
            "lockkeys" => "Lock Keys Flyout",
            "visualizer" => "Taskbar Visualizer",
            "system" => "System",
            _ => "Module"
        };
    }

    private void SetAboutButtonActive(bool active)
    {
        AboutNavButton.Background = active ? SidebarAboutActiveBrush : SidebarAboutInactiveBrush;
    }

    private void SelectSidebarTag(string tag)
    {
        foreach (var item in SidebarNavListBox.Items.OfType<ListBoxItem>())
        {
            if (item.Tag is string itemTag && string.Equals(itemTag, tag, StringComparison.OrdinalIgnoreCase))
            {
                SidebarNavListBox.SelectedItem = item;
                return;
            }
        }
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
        _lastDashboardCheck = DateTime.Now;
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
        _lastDashboardCheck = DateTime.Now;
        UpdateHomeSummary();
    }

    private void SidebarBackButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (_currentSection == MainSection.Home)
        {
            SetStatus("You are already on Home.", InfoBarSeverity.Informational);
            return;
        }

        SelectSidebarTag("home");
    }

    private void SidebarMenuButton_OnClick(object sender, RoutedEventArgs e)
    {
        SetStatus("Sidebar menu is pinned in this preview.", InfoBarSeverity.Informational);
    }

    private void SidebarNavListBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SidebarNavListBox.SelectedItem is not ListBoxItem selectedItem || selectedItem.Tag is not string tag)
        {
            return;
        }

        SetAboutButtonActive(false);

        switch (tag)
        {
            case "home":
                ShowSection(MainSection.Home);
                break;
            case "input":
            case "media":
                ShowSwitcherTab("input");
                break;
            case "output":
            case "widget":
                ShowSwitcherTab("output");
                break;
            case "system":
                ShowSwitcherTab("system");
                break;
            default:
                ShowPlaceholderPage(tag);
                break;
        }
    }

    private void AboutNavButton_OnClick(object sender, RoutedEventArgs e)
    {
        SidebarNavListBox.SelectedItem = null;
        SetAboutButtonActive(true);
        ShowSection(MainSection.About);
    }

    private void HomeSwitcherCardButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("input");
    }

    private void HomeSystemCardButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("system");
    }

    private void HomePlaceholderCardButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button || button.Tag is not string tag)
        {
            return;
        }

        SelectSidebarTag(tag);
    }

    private bool TryOpenExternalUrl(string url, string destinationName)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            return true;
        }
        catch (Exception ex)
        {
            SetStatus($"Unable to open {destinationName}: {ex.Message}", InfoBarSeverity.Error);
            return false;
        }
    }

    private void HomeViewUpdatesButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (TryOpenExternalUrl(ReleasesPageUrl, "release notes"))
        {
            SetStatus("Opened update history in browser.", InfoBarSeverity.Informational);
        }
    }

    private void HomeUpdateCheckerButton_OnClick(object sender, RoutedEventArgs e)
    {
        _lastDashboardCheck = DateTime.Now;
        UpdateHomeSummary();

        if (TryOpenExternalUrl(LatestReleasePageUrl, "latest release page"))
        {
            SetStatus("Update checker ran and opened the latest release page.", InfoBarSeverity.Success);
        }
    }

    private void HomeStoreButton_OnClick(object sender, RoutedEventArgs e)
    {
        SetStatus("Microsoft Store integration placeholder.", InfoBarSeverity.Informational);
    }

    private void HomeLogsButton_OnClick(object sender, RoutedEventArgs e)
    {
        SetStatus("Logs page placeholder.", InfoBarSeverity.Informational);
    }

    private void HomeBugButton_OnClick(object sender, RoutedEventArgs e)
    {
        SetStatus("Bug reporting flow placeholder.", InfoBarSeverity.Informational);
    }

    private void AboutOpenSystemButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("system");
    }

    private void AboutBackHomeButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("home");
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
