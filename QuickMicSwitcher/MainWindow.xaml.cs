using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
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
    private static readonly System.Windows.Media.Brush SidebarAboutActiveBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(53, 56, 61));

    private static readonly System.Windows.Media.Brush SidebarAboutInactiveBrush = System.Windows.Media.Brushes.Transparent;
    private static readonly System.Windows.Media.Brush UpdateNeutralIndicatorBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(112, 119, 132));
    private static readonly System.Windows.Media.Brush UpdateCheckingIndicatorBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(89, 166, 255));
    private static readonly System.Windows.Media.Brush UpdateSuccessIndicatorBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(91, 201, 91));
    private static readonly System.Windows.Media.Brush UpdateAvailableIndicatorBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(102, 189, 255));
    private static readonly System.Windows.Media.Brush UpdateWarningIndicatorBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(245, 184, 76));
    private static readonly System.Windows.Media.Brush UpdateErrorIndicatorBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(229, 83, 83));
    private static readonly System.Windows.Media.Brush UpdateGlyphDarkBrush =
        CreateFrozenBrush(System.Windows.Media.Color.FromRgb(13, 33, 16));
    private static readonly System.Windows.Media.Brush UpdateGlyphWhiteBrush = System.Windows.Media.Brushes.White;

    private readonly AudioDeviceService _audio = new();
    private readonly GitHubReleaseService _releaseService = new();
    private readonly SettingsStore _store = new();
    private readonly WindowsToastNotificationService _notifications = new();

    private AppSettings _settings = new();
    private System.Drawing.Icon? _appIcon;

    private HwndSource? _hwndSource;
    private IntPtr _windowHandle;

    private MainSection _currentSection = MainSection.Home;
    private string _currentSidebarTag = "home";
    private bool _allowExit;
    private bool _isUpdateCheckInProgress;
    private bool _isApplyingSettings;
    private bool _autoSaveEnabled;
    private DateTime? _lastUpdateCheck;

    public MainWindow()
    {
        SystemThemeWatcher.Watch(this, WindowBackdropType.Mica, updateAccents: true);

        InitializeComponent();

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        StateChanged += OnWindowStateChanged;
        Closing += OnWindowClosing;

        MicAComboBox.SelectionChanged += MicSelection_OnChanged;
        MicBComboBox.SelectionChanged += MicSelection_OnChanged;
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
            _autoSaveEnabled = false;
            SidebarVersionText.Text = GetDisplayVersion();
            _settings = _store.Load();
            RefreshDevices();
            ApplySettingsToUi();
            ApplyStartupSetting();
            RegisterHotkeyFromSettings();
            UpdateCurrentDefaultLabel();
            UpdateHomeSummary();
            _autoSaveEnabled = true;
            SetUpdateCardState(
                "Check updates",
                "Click to compare the installed app version with GitHub Releases.",
                "?",
                UpdateNeutralIndicatorBrush,
                UpdateGlyphWhiteBrush);

            SetStatus("Ready. App is running in tray and listening for hotkey.", InfoBarSeverity.Informational);
            _ = RunUpdateCheckAsync(openUpdatePage: false);
        }
        catch (Exception ex)
        {
            SetStatus($"Initialization failed: {ex.Message}", InfoBarSeverity.Error);
        }
    }

    private static string GetDisplayVersion()
    {
        return FormatVersion(GetApplicationVersion());
    }

    private static Version GetApplicationVersion()
    {
        var version = typeof(MainWindow).Assembly.GetName().Version;
        if (version is null)
        {
            return new Version(1, 0, 0);
        }

        var patch = version.Build < 0 ? 0 : version.Build;
        return new Version(version.Major, version.Minor, patch);
    }

    private static string FormatVersion(Version version)
    {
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
        SidebarBrandIcon.Source = iconSource;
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

        var wasApplyingSettings = _isApplyingSettings;
        _isApplyingSettings = true;

        try
        {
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
        }
        finally
        {
            _isApplyingSettings = wasApplyingSettings;
        }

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
        var wasApplyingSettings = _isApplyingSettings;
        _isApplyingSettings = true;

        try
        {
            StartWithWindowsToggle.IsChecked = _settings.StartWithWindows;
        }
        finally
        {
            _isApplyingSettings = wasApplyingSettings;
        }

        HotkeyTextBox.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        UpdateHomeSummary();
    }

    private void SaveSettings(string successMessage = "Settings auto-saved.")
    {
        _settings.MicAId = ResolveSelectedMicId(MicAComboBox);
        _settings.MicBId = ResolveSelectedMicId(MicBComboBox);
        _settings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;

        _store.Save(_settings);
        ApplyStartupSetting();
        UpdateHomeSummary();

        if (RegisterHotkeyFromSettings())
        {
            SetStatus(successMessage, InfoBarSeverity.Success);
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
        HomeLastCheckedText.Text = _lastUpdateCheck.HasValue
            ? $"Last checked: {_lastUpdateCheck.Value:dd.MM.yyyy H:mm:ss}"
            : "Last checked: --";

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

    private void SetUpdateCardState(
        string stateTitle,
        string details,
        string glyph,
        System.Windows.Media.Brush indicatorBrush,
        System.Windows.Media.Brush glyphBrush)
    {
        HomeUpdateStateText.Text = stateTitle;
        HomeUpdateDetailsText.Text = details;
        HomeUpdateIndicatorGlyph.Text = glyph;
        HomeUpdateIndicatorEllipse.Fill = indicatorBrush;
        HomeUpdateIndicatorGlyph.Foreground = glyphBrush;
    }

    private async Task RunUpdateCheckAsync(bool openUpdatePage)
    {
        if (_isUpdateCheckInProgress)
        {
            SetStatus("Update check is already running.", InfoBarSeverity.Informational);
            return;
        }

        _isUpdateCheckInProgress = true;
        HomeUpdateCheckerButton.IsEnabled = false;
        SetUpdateCardState(
            "Checking updates",
            "Reading latest release from GitHub...",
            "...",
            UpdateCheckingIndicatorBrush,
            UpdateGlyphWhiteBrush);

        var updatePageUrl = ReleasesPageUrl;

        try
        {
            var localVersion = GetApplicationVersion();
            var latestRelease = await _releaseService.GetLatestReleaseAsync();
            var localVersionText = FormatVersion(localVersion);
            var latestVersionText = FormatVersion(latestRelease.Version);
            updatePageUrl = latestRelease.ReleaseUrl;

            _lastUpdateCheck = DateTime.Now;
            UpdateHomeSummary();

            var comparison = localVersion.CompareTo(latestRelease.Version);

            if (comparison == 0)
            {
                SetUpdateCardState(
                    "Up to date",
                    $"Installed {localVersionText} matches latest GitHub release {latestVersionText}.",
                    "✓",
                    UpdateSuccessIndicatorBrush,
                    UpdateGlyphDarkBrush);
                SetStatus($"Version {localVersionText} is up to date.", InfoBarSeverity.Success);
            }
            else if (comparison < 0)
            {
                SetUpdateCardState(
                    "Update available",
                    $"Installed {localVersionText}. Latest GitHub release is {latestVersionText}.",
                    "↑",
                    UpdateAvailableIndicatorBrush,
                    UpdateGlyphDarkBrush);
                SetStatus($"Update available: {latestVersionText}.", InfoBarSeverity.Warning);
            }
            else
            {
                SetUpdateCardState(
                    "Local version is newer",
                    $"Installed {localVersionText} is newer than latest GitHub release {latestVersionText}.",
                    "!",
                    UpdateWarningIndicatorBrush,
                    UpdateGlyphDarkBrush);
                SetStatus(
                    $"Local version {localVersionText} is newer than latest GitHub release {latestVersionText}.",
                    InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex)
        {
            _lastUpdateCheck = DateTime.Now;
            UpdateHomeSummary();
            SetUpdateCardState(
                "Update check failed",
                ex.Message,
                "!",
                UpdateErrorIndicatorBrush,
                UpdateGlyphWhiteBrush);
            SetStatus($"Update check failed: {ex.Message}", InfoBarSeverity.Error);
        }
        finally
        {
            _isUpdateCheckInProgress = false;
            HomeUpdateCheckerButton.IsEnabled = true;
        }

        if (openUpdatePage)
        {
            TryOpenExternalUrl(updatePageUrl, "update page");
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

    private void UpdatePageTitle()
    {
        var title = _currentSection switch
        {
            MainSection.Home => "Home",
            MainSection.Switcher => GetSelectedSwitcherTabTitle(),
            MainSection.Placeholder => string.IsNullOrWhiteSpace(PlaceholderTitleText.Text)
                ? "Module"
                : PlaceholderTitleText.Text,
            MainSection.About => "About",
            _ => "QuickMicSwitcher"
        };

        WindowTitleBar.Title = title;
        WindowTitleBar.Icon = new SymbolIcon
        {
            Symbol = GetCurrentPageSymbol(),
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 1, 0, 0)
        };
    }

    private string GetSelectedSwitcherTabTitle()
    {
        if (SwitcherTabControl.SelectedItem is TabItem selectedTab)
        {
            var headerText = selectedTab.Header?.ToString();
            if (!string.IsNullOrWhiteSpace(headerText))
            {
                return headerText;
            }
        }

        return "Input changer";
    }

    private SymbolRegular GetCurrentPageSymbol()
    {
        return _currentSection switch
        {
            MainSection.Home => SymbolRegular.Home20,
            MainSection.Switcher => GetSidebarTagSymbol(GetSelectedSwitcherTabTag()),
            MainSection.Placeholder => GetSidebarTagSymbol(_currentSidebarTag),
            MainSection.About => SymbolRegular.Info20,
            _ => SymbolRegular.Home20
        };
    }

    private string GetSelectedSwitcherTabTag()
    {
        return SwitcherTabControl.SelectedIndex switch
        {
            1 => "output",
            2 => "system",
            _ => "input"
        };
    }

    private static SymbolRegular GetSidebarTagSymbol(string tag)
    {
        return NormalizeSidebarTag(tag) switch
        {
            "home" => SymbolRegular.Home20,
            "input" => SymbolRegular.Mic20,
            "output" => SymbolRegular.Desktop20,
            "nextup" => SymbolRegular.MusicNote220,
            "lockkeys" => SymbolRegular.LockClosed20,
            "visualizer" => SymbolRegular.DataLine20,
            "system" => SymbolRegular.Settings20,
            "about" => SymbolRegular.Info20,
            _ => SymbolRegular.Grid20
        };
    }

    private static string NormalizeSidebarTag(string tag)
    {
        return tag.ToLowerInvariant() switch
        {
            "media" => "input",
            "widget" => "output",
            _ => tag.ToLowerInvariant()
        };
    }

    private void UpdateSwitcherPageHeader()
    {
        var pageTitle = GetSelectedSwitcherTabTitle();
        SwitcherPageTitleText.Text = pageTitle;
        SwitcherPageSubtitleText.Text = pageTitle switch
        {
            "Input changer" => "Configure microphone switching behavior.",
            "Output changer" => "Configure output switching behavior.",
            "System" => "Configure application behavior and startup options.",
            _ => "Configure module behavior."
        };
    }

    private void ShowSection(MainSection section)
    {
        _currentSection = section;

        HomePagePanel.Visibility = section == MainSection.Home ? Visibility.Visible : Visibility.Collapsed;
        SwitcherPagePanel.Visibility = section == MainSection.Switcher ? Visibility.Visible : Visibility.Collapsed;
        PlaceholderPagePanel.Visibility = section == MainSection.Placeholder ? Visibility.Visible : Visibility.Collapsed;
        AboutPagePanel.Visibility = section == MainSection.About ? Visibility.Visible : Visibility.Collapsed;
        UpdatePageTitle();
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

        _currentSidebarTag = NormalizeSidebarTag(tag);
        UpdateSwitcherPageHeader();
        UpdatePageTitle();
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
        SaveSettings($"Hotkey saved automatically: {HotkeyTextBox.Text}");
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

        if (!_autoSaveEnabled || _isApplyingSettings)
        {
            return;
        }

        SaveSettings();
    }

    private void MicSelection_OnChanged(object sender, SelectionChangedEventArgs e)
    {
        SyncMicSelectionFromUi();

        if (!_autoSaveEnabled || _isApplyingSettings)
        {
            return;
        }

        SaveSettings();
    }

    private void SwitcherTabControl_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_currentSection != MainSection.Switcher)
        {
            return;
        }

        UpdateSwitcherPageHeader();
        UpdatePageTitle();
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

        _currentSidebarTag = NormalizeSidebarTag(tag);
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
        _currentSidebarTag = "about";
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

    private async void HomeUpdateCheckerButton_OnClick(object sender, RoutedEventArgs e)
    {
        await RunUpdateCheckAsync(openUpdatePage: true);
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
