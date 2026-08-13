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
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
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

    private const int InputHotkeyId = 0xBEEF;
    private const int OutputHotkeyId = 0xBEEE;
    private const string ReleasesPageUrl = "https://github.com/Firexik/QuickMicSwitcher/releases";
    private const string NewIssuePageUrl = "https://github.com/Firexik/QuickMicSwitcher/issues/new/choose";
    private const string MicrosoftStoreSearchUri = "ms-windows-store://search/?query=QuickMicSwitcher";
    private const string MicrosoftStoreSearchWebUrl = "https://apps.microsoft.com/search?query=QuickMicSwitcher";
    private const string ConfigurationFileFilter =
        "QuickMicSwitcher configuration (*.qms.json)|*.qms.json|JSON files (*.json)|*.json|All files (*.*)|*.*";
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
    private readonly bool _launchSilently;
    private DateTime? _lastUpdateCheck;

    public MainWindow()
        : this(false)
    {
    }

    public MainWindow(bool launchSilently)
    {
        _launchSilently = launchSilently;
        AppLogger.Info(nameof(MainWindow), "Main window constructor started.");
        SystemThemeWatcher.Watch(this, WindowBackdropType.Mica, updateAccents: true);

        InitializeComponent();

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        StateChanged += OnWindowStateChanged;
        Closing += OnWindowClosing;

        MicAComboBox.SelectionChanged += MicSelection_OnChanged;
        MicBComboBox.SelectionChanged += MicSelection_OnChanged;
        OutputAComboBox.SelectionChanged += OutputSelection_OnChanged;
        OutputBComboBox.SelectionChanged += OutputSelection_OnChanged;
        StartWithWindowsToggle.Checked += StartWithWindowsToggle_OnChanged;
        StartWithWindowsToggle.Unchecked += StartWithWindowsToggle_OnChanged;
        StartSilentlyToggle.Checked += StartSilentlyToggle_OnChanged;
        StartSilentlyToggle.Unchecked += StartSilentlyToggle_OnChanged;

        _appIcon = LoadApplicationIcon();
        ApplyWindowIcon();

        SelectSidebarTag("home");
        ShowSection(MainSection.Home);

        if (_launchSilently)
        {
            WindowState = WindowState.Minimized;
            AppLogger.Info(nameof(MainWindow), "Window configured for silent startup launch.");
        }

        AppLogger.Info(nameof(MainWindow), "Main window constructor completed.");
    }

    private static System.Windows.Media.Brush CreateFrozenBrush(System.Windows.Media.Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        EnsureWindowHandle();
        AppLogger.Debug(nameof(MainWindow), $"Source initialized. HWND: 0x{_windowHandle.ToInt64():X}");
    }

    // On this window (FluentWindow + Mica backdrop), SourceInitialized has been observed firing
    // AFTER the Loaded event that triggers Init(), so RegisterHotkeysFromSettings() could otherwise
    // run with _windowHandle still IntPtr.Zero and silently register no global hotkeys at all.
    // WindowInteropHelper.EnsureHandle() forces the HWND (and, as a side effect, SourceInitialized)
    // to exist synchronously, regardless of that ordering. Idempotent so either caller can run first.
    private IntPtr EnsureWindowHandle()
    {
        if (_windowHandle != IntPtr.Zero)
        {
            return _windowHandle;
        }

        _windowHandle = new WindowInteropHelper(this).EnsureHandle();

        if (_windowHandle != IntPtr.Zero && _hwndSource == null)
        {
            _hwndSource = HwndSource.FromHwnd(_windowHandle);
            _hwndSource?.AddHook(WindowProcedure);
        }

        return _windowHandle;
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
            AppLogger.Info(nameof(MainWindow), "Application initialization started.");
            SidebarVersionText.Text = GetDisplayVersion();
            _settings = _store.Load();
            RefreshDevices();
            ApplySettingsToUi();
            ApplyStartupSetting();
            RegisterHotkeysFromSettings();
            UpdateCurrentDefaultInputLabel();
            UpdateCurrentDefaultOutputLabel();
            UpdateHomeSummary();
            _autoSaveEnabled = true;
            SetUpdateCardState(
                "Check updates",
                "Click to compare the installed app version with GitHub Releases.",
                "?",
                UpdateNeutralIndicatorBrush,
                UpdateGlyphWhiteBrush);

            SetStatus("Ready. App is running in tray and listening for hotkeys.", InfoBarSeverity.Informational);
            ApplySilentStartupIfRequested();
            _ = RunUpdateCheckAsync(openUpdatePage: false);
            AppLogger.Info(nameof(MainWindow), "Application initialization completed.");
        }
        catch (Exception ex)
        {
            AppLogger.Error(nameof(MainWindow), "Initialization failed.", ex);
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
            return new Version(0, 0, 0);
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
        IReadOnlyList<AudioDeviceInfo> inputDevices;
        IReadOnlyList<AudioDeviceInfo> outputDevices;

        try
        {
            inputDevices = _audio.GetCaptureDevices();
        }
        catch (Exception ex)
        {
            SetStatus($"Failed to read microphones: {ex.Message}", InfoBarSeverity.Error);
            return;
        }

        try
        {
            outputDevices = _audio.GetRenderDevices();
        }
        catch (Exception ex)
        {
            SetStatus($"Failed to read output devices: {ex.Message}", InfoBarSeverity.Error);
            return;
        }

        var wasApplyingSettings = _isApplyingSettings;
        _isApplyingSettings = true;

        try
        {
            MicAComboBox.ItemsSource = inputDevices;
            MicBComboBox.ItemsSource = inputDevices.ToList();
            OutputAComboBox.ItemsSource = outputDevices;
            OutputBComboBox.ItemsSource = outputDevices.ToList();

            ApplyStoredSelection(MicAComboBox, inputDevices, _settings.MicAId);
            ApplyStoredSelection(MicBComboBox, inputDevices, _settings.MicBId);
            ApplyStoredSelection(OutputAComboBox, outputDevices, _settings.OutputAId);
            ApplyStoredSelection(OutputBComboBox, outputDevices, _settings.OutputBId);

            SyncMicSelectionFromUi();
            SyncOutputSelectionFromUi();
        }
        finally
        {
            _isApplyingSettings = wasApplyingSettings;
        }

        UpdateCurrentDefaultInputLabel(inputDevices);
        UpdateCurrentDefaultOutputLabel(outputDevices);
        UpdateHomeSummary(inputDevices, outputDevices);

        if (inputDevices.Count == 0 && outputDevices.Count == 0)
        {
            SetStatus("No active input or output devices found. Connect hardware and refresh.", InfoBarSeverity.Warning);
            return;
        }

        if (inputDevices.Count == 0)
        {
            SetStatus($"Loaded {outputDevices.Count} output devices. No active input devices found.", InfoBarSeverity.Warning);
            return;
        }

        if (outputDevices.Count == 0)
        {
            SetStatus($"Loaded {inputDevices.Count} input devices. No active output devices found.", InfoBarSeverity.Warning);
            return;
        }

        SetStatus($"Loaded {inputDevices.Count} input and {outputDevices.Count} output devices.", InfoBarSeverity.Informational);
    }

    private void ApplySettingsToUi()
    {
        var wasApplyingSettings = _isApplyingSettings;
        _isApplyingSettings = true;

        try
        {
            StartWithWindowsToggle.IsChecked = _settings.StartWithWindows;
            StartSilentlyToggle.IsChecked = _settings.StartSilentlyWithWindows;
            UpdateStartupToggleAvailability();
        }
        finally
        {
            _isApplyingSettings = wasApplyingSettings;
        }

        InputHotkeyTextBox.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        OutputHotkeyTextBox.Text = FormatHotkey(_settings.OutputHotkeyModifiers, _settings.OutputHotkeyKey);
        UpdateHomeSummary();
    }

    private void SaveSettings(string successMessage = "Settings auto-saved.")
    {
        _settings.MicAId = ResolveSelectedDeviceIdOrFallback(MicAComboBox, _settings.MicAId);
        _settings.MicBId = ResolveSelectedDeviceIdOrFallback(MicBComboBox, _settings.MicBId);
        _settings.OutputAId = ResolveSelectedDeviceIdOrFallback(OutputAComboBox, _settings.OutputAId);
        _settings.OutputBId = ResolveSelectedDeviceIdOrFallback(OutputBComboBox, _settings.OutputBId);
        _settings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;
        _settings.StartSilentlyWithWindows = _settings.StartWithWindows && StartSilentlyToggle.IsChecked == true;

        try
        {
            _store.Save(_settings);
            ApplyStartupSetting();
            UpdateHomeSummary();

            if (RegisterHotkeysFromSettings())
            {
                SetStatus(successMessage, InfoBarSeverity.Success);
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error(nameof(MainWindow), "Failed to save settings.", ex);
            SetStatus($"Saving settings failed: {ex.Message}", InfoBarSeverity.Error);
        }
    }

    private void ApplyStartupSetting()
    {
        try
        {
            StartupManager.SetEnabled(_settings.StartWithWindows, _settings.StartSilentlyWithWindows);
        }
        catch (Exception ex)
        {
            AppLogger.Error(nameof(MainWindow), "Failed to apply startup setting.", ex);
            SetStatus($"Unable to update startup behavior: {ex.Message}", InfoBarSeverity.Warning);
        }
    }

    private void UpdateStartupToggleAvailability()
    {
        var isStartupEnabled = StartWithWindowsToggle.IsChecked == true;
        StartSilentlyToggle.IsEnabled = isStartupEnabled;

        if (!isStartupEnabled && StartSilentlyToggle.IsChecked == true)
        {
            StartSilentlyToggle.IsChecked = false;
        }
    }

    private void ApplySilentStartupIfRequested()
    {
        if (!_launchSilently)
        {
            return;
        }

        if (!_settings.StartWithWindows || !_settings.StartSilentlyWithWindows)
        {
            AppLogger.Info(nameof(MainWindow), "Silent startup request ignored because the option is disabled.");
            return;
        }

        Hide();
        AppLogger.Info(nameof(MainWindow), "Application started silently in tray.");
        SetStatus("Started silently in background. Use tray icon to reopen settings.", InfoBarSeverity.Informational);
    }

    private bool RegisterHotkeysFromSettings()
    {
        if (EnsureWindowHandle() == IntPtr.Zero)
        {
            return false;
        }

        NativeHotkey.UnregisterHotKey(_windowHandle, InputHotkeyId);
        NativeHotkey.UnregisterHotKey(_windowHandle, OutputHotkeyId);

        if (_settings.HotkeyModifiers == _settings.OutputHotkeyModifiers && _settings.HotkeyKey == _settings.OutputHotkeyKey)
        {
            // Windows lets the same window register one key combo under two different hotkey ids without
            // failing either call, but only one id then actually receives WM_HOTKEY for presses of that combo.
            // Refuse this state outright instead of leaving input/output ambiguously tied to a single shortcut.
            SetStatus(
                $"Input and output shortcuts are both set to {FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey)}. Choose two different shortcuts.",
                InfoBarSeverity.Warning);
            return false;
        }

        var failures = new List<string>(2);

        if (!NativeHotkey.RegisterHotKey(_windowHandle, InputHotkeyId, _settings.HotkeyModifiers, _settings.HotkeyKey))
        {
            failures.Add($"input {FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey)} (Win32: {Marshal.GetLastWin32Error()})");
        }

        if (!NativeHotkey.RegisterHotKey(_windowHandle, OutputHotkeyId, _settings.OutputHotkeyModifiers, _settings.OutputHotkeyKey))
        {
            failures.Add($"output {FormatHotkey(_settings.OutputHotkeyModifiers, _settings.OutputHotkeyKey)} (Win32: {Marshal.GetLastWin32Error()})");
        }

        if (failures.Count == 0)
        {
            return true;
        }

        SetStatus(
            $"Hotkey registration failed for {string.Join(" | ", failures)}. Choose different shortcuts.",
            InfoBarSeverity.Warning);
        return false;
    }

    private IntPtr WindowProcedure(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == SingleInstanceGuard.ShowMainWindowMessage)
        {
            AppLogger.Info(nameof(MainWindow), "Duplicate launch attempt detected; bringing this instance to the foreground.");
            BringToForeground();
            handled = true;
            return IntPtr.Zero;
        }

        if (msg != NativeHotkey.WM_HOTKEY)
        {
            return IntPtr.Zero;
        }

        var hotkeyId = wParam.ToInt32();

        if (hotkeyId == InputHotkeyId)
        {
            ToggleMic();
            handled = true;
        }
        else if (hotkeyId == OutputHotkeyId)
        {
            ToggleOutput();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ToggleMic()
    {
        SyncMicSelectionFromUi();

        if (string.IsNullOrWhiteSpace(_settings.MicAId) || string.IsNullOrWhiteSpace(_settings.MicBId))
        {
            SetStatus("Please select both Input A and Input B first.", InfoBarSeverity.Warning);
            return;
        }

        if (_settings.MicAId == _settings.MicBId)
        {
            SetStatus("Input A and Input B must be different devices.", InfoBarSeverity.Warning);
            return;
        }

        IReadOnlyList<AudioDeviceInfo> inputDevices;
        try
        {
            inputDevices = _audio.GetCaptureDevices();
        }
        catch (Exception ex)
        {
            SetStatus($"Cannot read input device list: {ex.Message}", InfoBarSeverity.Error);
            return;
        }

        var micAExists = inputDevices.Any(d => d.Id == _settings.MicAId);
        var micBExists = inputDevices.Any(d => d.Id == _settings.MicBId);

        if (!micAExists || !micBExists)
        {
            SetStatus("Selected input device is no longer available. Refresh devices and choose again.", InfoBarSeverity.Warning);
            return;
        }

        var current = _audio.GetDefaultCaptureDeviceId();
        var target = current == _settings.MicAId ? _settings.MicBId : _settings.MicAId;

        if (string.IsNullOrWhiteSpace(target))
        {
            SetStatus("Target input device is not set.", InfoBarSeverity.Warning);
            return;
        }

        try
        {
            _audio.SetDefaultCaptureDevice(target);

            var targetName = inputDevices.FirstOrDefault(d => d.Id == target)?.Name ?? "Unknown device";

            UpdateCurrentDefaultInputLabel(inputDevices);
            UpdateHomeSummary(knownInputDevices: inputDevices);

            var successMessage = $"Switched input to: {targetName}";

            if (TryShowSwitchNotification(SwitchedDeviceKind.Input, targetName, out var notificationError))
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

    private void ToggleOutput()
    {
        SyncOutputSelectionFromUi();

        if (string.IsNullOrWhiteSpace(_settings.OutputAId) || string.IsNullOrWhiteSpace(_settings.OutputBId))
        {
            SetStatus("Please select both Output A and Output B first.", InfoBarSeverity.Warning);
            return;
        }

        if (_settings.OutputAId == _settings.OutputBId)
        {
            SetStatus("Output A and Output B must be different devices.", InfoBarSeverity.Warning);
            return;
        }

        IReadOnlyList<AudioDeviceInfo> outputDevices;
        try
        {
            outputDevices = _audio.GetRenderDevices();
        }
        catch (Exception ex)
        {
            SetStatus($"Cannot read output device list: {ex.Message}", InfoBarSeverity.Error);
            return;
        }

        var outputAExists = outputDevices.Any(d => d.Id == _settings.OutputAId);
        var outputBExists = outputDevices.Any(d => d.Id == _settings.OutputBId);

        if (!outputAExists || !outputBExists)
        {
            SetStatus("Selected output device is no longer available. Refresh devices and choose again.", InfoBarSeverity.Warning);
            return;
        }

        var current = _audio.GetDefaultRenderDeviceId();
        var target = current == _settings.OutputAId ? _settings.OutputBId : _settings.OutputAId;

        if (string.IsNullOrWhiteSpace(target))
        {
            SetStatus("Target output device is not set.", InfoBarSeverity.Warning);
            return;
        }

        try
        {
            _audio.SetDefaultRenderDevice(target);

            var targetName = outputDevices.FirstOrDefault(d => d.Id == target)?.Name ?? "Unknown device";

            UpdateCurrentDefaultOutputLabel(outputDevices);
            UpdateHomeSummary(knownOutputDevices: outputDevices);

            var successMessage = $"Switched output to: {targetName}";

            if (TryShowSwitchNotification(SwitchedDeviceKind.Output, targetName, out var notificationError))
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

    private void UpdateCurrentDefaultInputLabel(IReadOnlyList<AudioDeviceInfo>? knownInputDevices = null)
    {
        var devices = knownInputDevices ?? _audio.GetCaptureDevices();
        var currentId = _audio.GetDefaultCaptureDeviceId();
        var currentName = devices.FirstOrDefault(d => d.Id == currentId)?.Name ?? "Unknown";

        CurrentDefaultText.Text = $"Current default input: {currentName}";
    }

    private void UpdateCurrentDefaultOutputLabel(IReadOnlyList<AudioDeviceInfo>? knownOutputDevices = null)
    {
        var devices = knownOutputDevices ?? _audio.GetRenderDevices();
        var currentId = _audio.GetDefaultRenderDeviceId();
        var currentName = devices.FirstOrDefault(d => d.Id == currentId)?.Name ?? "Unknown";

        CurrentDefaultOutputText.Text = $"Current default output: {currentName}";
    }

    private void UpdateHomeSummary(
        IReadOnlyList<AudioDeviceInfo>? knownInputDevices = null,
        IReadOnlyList<AudioDeviceInfo>? knownOutputDevices = null)
    {
        var micAText = GetSelectedDeviceName(MicAComboBox, _settings.MicAId, knownInputDevices);
        var micBText = GetSelectedDeviceName(MicBComboBox, _settings.MicBId, knownInputDevices);
        var outputAText = GetSelectedDeviceName(OutputAComboBox, _settings.OutputAId, knownOutputDevices);
        var outputBText = GetSelectedDeviceName(OutputBComboBox, _settings.OutputBId, knownOutputDevices);

        HomeMicPairText.Text = $"{micAText} / {micBText}";
        HomeOutputPairText.Text = $"{outputAText} / {outputBText}";
        HomeHotkeySummaryText.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        HomeOutputHotkeySummaryText.Text = FormatHotkey(_settings.OutputHotkeyModifiers, _settings.OutputHotkeyKey);
        HomeOptionsSummaryText.Text = _settings.StartWithWindows
            ? _settings.StartSilentlyWithWindows
                ? "Startup enabled (silent)"
                : "Startup enabled"
            : "Startup disabled";
        HomeLastCheckedText.Text = _lastUpdateCheck.HasValue
            ? $"Last checked: {_lastUpdateCheck.Value:dd.MM.yyyy H:mm:ss}"
            : "Last checked: --";

        int? inputCount = knownInputDevices?.Count;
        int? outputCount = knownOutputDevices?.Count;

        if (!inputCount.HasValue)
        {
            try
            {
                inputCount = _audio.GetCaptureDevices().Count;
            }
            catch
            {
                inputCount = null;
            }
        }

        if (!outputCount.HasValue)
        {
            try
            {
                outputCount = _audio.GetRenderDevices().Count;
            }
            catch
            {
                outputCount = null;
            }
        }

        HomeDeviceCountText.Text = inputCount.HasValue && outputCount.HasValue
            ? $"{inputCount.Value} input / {outputCount.Value} output devices"
            : "Device list unavailable";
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

    private string GetSelectedDeviceName(
        System.Windows.Controls.ComboBox comboBox,
        string? configuredId,
        IReadOnlyList<AudioDeviceInfo>? knownDevices)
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
        WindowTitleBar.Icon = CreatePageHeaderIcon(GetCurrentPageSymbol());
    }

    private static IconElement CreatePageHeaderIcon(SymbolRegular symbol)
    {
        return new SymbolIcon(symbol, fontSize: 14);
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

        return "Input";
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
            2 => "options",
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
            "options" => SymbolRegular.Settings20,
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
            "system" => "options",
            _ => tag.ToLowerInvariant()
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
            "options" => 2,
            "system" => 2,
            _ => 0
        };

        _currentSidebarTag = NormalizeSidebarTag(tag);
        UpdatePageTitle();
    }

    private void ShowSettingsWindow()
    {
        SelectSidebarTag("options");
        BringToForeground();
    }

    private void BringToForeground()
    {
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
            "media" => "Input",
            "input" => "Input",
            "widget" => "Output",
            "output" => "Output",
            "nextup" => "Next Up Flyout",
            "lockkeys" => "Lock Keys Flyout",
            "visualizer" => "Taskbar Visualizer",
            "options" => "Options",
            "system" => "Options",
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

    private void CaptureInputHotkey()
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

        if (captureWindow.Modifiers == _settings.OutputHotkeyModifiers && captureWindow.Key == _settings.OutputHotkeyKey)
        {
            SetStatus(
                $"{FormatHotkey(captureWindow.Modifiers, captureWindow.Key)} is already used for the output shortcut. Choose a different key.",
                InfoBarSeverity.Warning);
            return;
        }

        _settings.HotkeyModifiers = captureWindow.Modifiers;
        _settings.HotkeyKey = captureWindow.Key;

        InputHotkeyTextBox.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
        SaveSettings($"Input hotkey saved automatically: {InputHotkeyTextBox.Text}");
    }

    private void CaptureOutputHotkey()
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

        if (captureWindow.Modifiers == _settings.HotkeyModifiers && captureWindow.Key == _settings.HotkeyKey)
        {
            SetStatus(
                $"{FormatHotkey(captureWindow.Modifiers, captureWindow.Key)} is already used for the input shortcut. Choose a different key.",
                InfoBarSeverity.Warning);
            return;
        }

        _settings.OutputHotkeyModifiers = captureWindow.Modifiers;
        _settings.OutputHotkeyKey = captureWindow.Key;

        OutputHotkeyTextBox.Text = FormatHotkey(_settings.OutputHotkeyModifiers, _settings.OutputHotkeyKey);
        SaveSettings($"Output hotkey saved automatically: {OutputHotkeyTextBox.Text}");
    }

    private AppSettings CaptureCurrentSettingsSnapshot()
    {
        return new AppSettings
        {
            MicAId = ResolveSelectedDeviceId(MicAComboBox) ?? _settings.MicAId,
            MicBId = ResolveSelectedDeviceId(MicBComboBox) ?? _settings.MicBId,
            OutputAId = ResolveSelectedDeviceId(OutputAComboBox) ?? _settings.OutputAId,
            OutputBId = ResolveSelectedDeviceId(OutputBComboBox) ?? _settings.OutputBId,
            HotkeyModifiers = _settings.HotkeyModifiers,
            HotkeyKey = _settings.HotkeyKey,
            OutputHotkeyModifiers = _settings.OutputHotkeyModifiers,
            OutputHotkeyKey = _settings.OutputHotkeyKey,
            StartWithWindows = StartWithWindowsToggle.IsChecked == true,
            StartSilentlyWithWindows = StartWithWindowsToggle.IsChecked == true && StartSilentlyToggle.IsChecked == true
        };
    }

    private static string BuildDefaultConfigurationExportName()
    {
        return $"quickmicswitcher-settings-{DateTime.Now:yyyyMMdd-HHmmss}.qms.json";
    }

    private void ExportConfiguration()
    {
        var settingsToExport = CaptureCurrentSettingsSnapshot();
        var dialog = new SaveFileDialog
        {
            Title = "Export configuration",
            Filter = ConfigurationFileFilter,
            DefaultExt = ".json",
            AddExtension = true,
            FileName = BuildDefaultConfigurationExportName(),
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            _store.SaveToFile(settingsToExport, dialog.FileName);
            SetStatus($"Configuration exported to: {dialog.FileName}", InfoBarSeverity.Success);
        }
        catch (Exception ex)
        {
            SetStatus($"Export failed: {ex.Message}", InfoBarSeverity.Error);
        }
    }

    private void ImportConfiguration()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import configuration",
            Filter = ConfigurationFileFilter,
            Multiselect = false,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var importedSettings = _store.LoadFromFile(dialog.FileName);
            _settings = importedSettings;

            _autoSaveEnabled = false;
            try
            {
                RefreshDevices();
                ApplySettingsToUi();
            }
            finally
            {
                _autoSaveEnabled = true;
            }

            ApplyStartupSetting();
            _store.Save(_settings);
            var hotkeysRegistered = RegisterHotkeysFromSettings();

            if (hotkeysRegistered)
            {
                SetStatus($"Configuration imported from: {dialog.FileName}", InfoBarSeverity.Success);
            }
            else
            {
                SetStatus(
                    $"Configuration imported from: {dialog.FileName}. Some hotkeys could not be registered.",
                    InfoBarSeverity.Warning);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Import failed: {ex.Message}", InfoBarSeverity.Error);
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
        AppLogger.Info(nameof(MainWindow), "Window minimized to tray.");
        SetStatus("Window hidden to tray.", InfoBarSeverity.Informational);
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_allowExit)
        {
            e.Cancel = true;
            Hide();
            AppLogger.Info(nameof(MainWindow), "Window close intercepted, app kept in tray.");
            SetStatus("Window hidden. Use tray icon to reopen.", InfoBarSeverity.Informational);
            return;
        }

        AppLogger.Info(nameof(MainWindow), "Window closing with exit allowed.");
        CleanupResources();
    }

    private void ExitApplication()
    {
        AppLogger.Info(nameof(MainWindow), "Exit requested from UI/tray.");
        _allowExit = true;
        Close();
    }

    private void CleanupResources()
    {
        if (_windowHandle != IntPtr.Zero)
        {
            NativeHotkey.UnregisterHotKey(_windowHandle, InputHotkeyId);
            NativeHotkey.UnregisterHotKey(_windowHandle, OutputHotkeyId);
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

        AppLogger.Info(nameof(MainWindow), "Resources cleaned up.");
    }

    private void SetStatus(string message, InfoBarSeverity severity)
    {
        StatusInfoBar.Title = "Status";
        StatusInfoBar.Message = message;
        StatusInfoBar.Severity = severity;
        StatusInfoBar.IsOpen = true;

        switch (severity)
        {
            case InfoBarSeverity.Error:
                AppLogger.Error(nameof(MainWindow), message);
                break;
            case InfoBarSeverity.Warning:
                AppLogger.Warning(nameof(MainWindow), message);
                break;
            default:
                AppLogger.Info(nameof(MainWindow), message);
                break;
        }
    }

    private bool TryShowSwitchNotification(SwitchedDeviceKind switchedDeviceKind, string targetName, out string errorMessage)
    {
        try
        {
            _notifications.ShowDeviceSwitched(switchedDeviceKind, targetName);
            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = string.IsNullOrWhiteSpace(ex.Message) ? ex.GetType().Name : ex.Message;
            AppLogger.Error(nameof(MainWindow), "Failed to show switch notification.", ex);
            return false;
        }
    }

    private void SyncMicSelectionFromUi()
    {
        _settings.MicAId = ResolveSelectedDeviceIdOrFallback(MicAComboBox, _settings.MicAId);
        _settings.MicBId = ResolveSelectedDeviceIdOrFallback(MicBComboBox, _settings.MicBId);
        UpdateHomeSummary();
    }

    private void SyncOutputSelectionFromUi()
    {
        _settings.OutputAId = ResolveSelectedDeviceIdOrFallback(OutputAComboBox, _settings.OutputAId);
        _settings.OutputBId = ResolveSelectedDeviceIdOrFallback(OutputBComboBox, _settings.OutputBId);
        UpdateHomeSummary();
    }

    private static string? ResolveSelectedDeviceIdOrFallback(System.Windows.Controls.ComboBox comboBox, string? fallbackId)
    {
        var selectedId = ResolveSelectedDeviceId(comboBox);
        return string.IsNullOrWhiteSpace(selectedId) ? fallbackId : selectedId;
    }

    private static void ApplyStoredSelection(
        System.Windows.Controls.ComboBox comboBox,
        IReadOnlyList<AudioDeviceInfo> devices,
        string? storedDeviceId)
    {
        if (string.IsNullOrWhiteSpace(storedDeviceId))
        {
            return;
        }

        var matchingDevice = devices.FirstOrDefault(d => d.Id == storedDeviceId);
        if (matchingDevice is null)
        {
            return;
        }

        comboBox.SelectedValue = storedDeviceId;
        // Some control states keep SelectedValue null even when an item exists; force object-based selection.
        if (!string.Equals(ResolveSelectedDeviceId(comboBox), storedDeviceId, StringComparison.Ordinal))
        {
            comboBox.SelectedItem = matchingDevice;
        }
    }

    private static string? ResolveSelectedDeviceId(System.Windows.Controls.ComboBox comboBox)
    {
        if (comboBox.SelectedValue is string selectedValue && !string.IsNullOrWhiteSpace(selectedValue))
        {
            return selectedValue;
        }

        return comboBox.SelectedItem is AudioDeviceInfo device ? device.Id : null;
    }

    private void StartWithWindowsToggle_OnChanged(object sender, RoutedEventArgs e)
    {
        if (_isApplyingSettings)
        {
            return;
        }

        var startupEnabled = StartWithWindowsToggle.IsChecked == true;
        _settings.StartWithWindows = startupEnabled;

        var wasApplyingSettings = _isApplyingSettings;
        _isApplyingSettings = true;

        try
        {
            UpdateStartupToggleAvailability();
        }
        finally
        {
            _isApplyingSettings = wasApplyingSettings;
        }

        _settings.StartSilentlyWithWindows = startupEnabled && StartSilentlyToggle.IsChecked == true;
        UpdateHomeSummary();

        if (!_autoSaveEnabled)
        {
            return;
        }

        SaveSettings();
    }

    private void StartSilentlyToggle_OnChanged(object sender, RoutedEventArgs e)
    {
        if (_isApplyingSettings)
        {
            return;
        }

        _settings.StartSilentlyWithWindows = StartWithWindowsToggle.IsChecked == true && StartSilentlyToggle.IsChecked == true;
        UpdateHomeSummary();

        if (!_autoSaveEnabled)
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

    private void OutputSelection_OnChanged(object sender, SelectionChangedEventArgs e)
    {
        SyncOutputSelectionFromUi();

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

        UpdatePageTitle();
    }

    private void HeaderDragArea_OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton != System.Windows.Input.MouseButton.Left || e.ClickCount > 1)
        {
            return;
        }

        try
        {
            DragMove();
            e.Handled = true;
        }
        catch (InvalidOperationException)
        {
            // Ignore invalid drag transitions triggered by rapid input changes.
        }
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
            case "options":
            case "system":
                ShowSwitcherTab("options");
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

    private void HomeOutputCardButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("output");
    }

    private void HomeOptionsCardButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("options");
    }

    private void HomePlaceholderCardButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button || button.Tag is not string tag)
        {
            return;
        }

        SelectSidebarTag(tag);
    }

    private bool TryOpenExternalUrl(string url, string destinationName, bool showErrorStatus = true)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            AppLogger.Info(nameof(MainWindow), $"Opened external destination ({destinationName}): {url}");
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error(nameof(MainWindow), $"Unable to open {destinationName}: {url}", ex);

            if (showErrorStatus)
            {
                SetStatus($"Unable to open {destinationName}: {ex.Message}", InfoBarSeverity.Error);
            }

            return false;
        }
    }

    private bool TryOpenLogLocation()
    {
        AppPaths.EnsureAppDataDirectory();

        try
        {
            if (!File.Exists(AppLogger.LogFilePath))
            {
                File.WriteAllText(AppLogger.LogFilePath, string.Empty);
                AppLogger.Debug(nameof(MainWindow), $"Created missing log file: {AppLogger.LogFilePath}");
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{AppLogger.LogFilePath}\"",
                UseShellExecute = true
            });

            AppLogger.Info(nameof(MainWindow), $"Opened log file location: {AppLogger.LogFilePath}");
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error(nameof(MainWindow), "Failed to open log file selection.", ex);
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = AppPaths.AppDataDirectory,
                UseShellExecute = true
            });

            AppLogger.Info(nameof(MainWindow), $"Opened AppData folder fallback: {AppPaths.AppDataDirectory}");
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error(nameof(MainWindow), "Failed to open AppData folder fallback.", ex);
            SetStatus($"Unable to open logs folder: {ex.Message}", InfoBarSeverity.Error);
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
        if (TryOpenExternalUrl(MicrosoftStoreSearchUri, "Microsoft Store app", showErrorStatus: false))
        {
            SetStatus("Opened Microsoft Store search.", InfoBarSeverity.Informational);
            return;
        }

        if (TryOpenExternalUrl(MicrosoftStoreSearchWebUrl, "Microsoft Store website"))
        {
            SetStatus("Opened Microsoft Store website search.", InfoBarSeverity.Informational);
        }
    }

    private void HomeLogsButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (TryOpenLogLocation())
        {
            SetStatus($"Opened logs folder: {AppPaths.AppDataDirectory}", InfoBarSeverity.Informational);
        }
    }

    private void HomeBugButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (TryOpenExternalUrl(NewIssuePageUrl, "bug report page"))
        {
            SetStatus("Opened GitHub bug report page.", InfoBarSeverity.Informational);
        }
    }

    private void AboutOpenSystemButton_OnClick(object sender, RoutedEventArgs e)
    {
        SelectSidebarTag("options");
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

    private void SwitchOutputNowButton_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleOutput();
    }

    private void CaptureInputHotkeyButton_OnClick(object sender, RoutedEventArgs e)
    {
        CaptureInputHotkey();
    }

    private void CaptureOutputHotkeyButton_OnClick(object sender, RoutedEventArgs e)
    {
        CaptureOutputHotkey();
    }

    private void ExportConfigurationButton_OnClick(object sender, RoutedEventArgs e)
    {
        ExportConfiguration();
    }

    private void ImportConfigurationButton_OnClick(object sender, RoutedEventArgs e)
    {
        ImportConfiguration();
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

    private void TraySwitchOutputNowMenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        ToggleOutput();
    }

    private void TrayExitMenuItem_OnClick(object sender, RoutedEventArgs e)
    {
        ExitApplication();
    }
}
