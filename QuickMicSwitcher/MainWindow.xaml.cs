using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;
using Forms = System.Windows.Forms;

namespace QuickMicSwitcher;

public partial class MainWindow
{
    private const int HotkeyId = 0xBEEF;

    private readonly AudioDeviceService _audio = new();
    private readonly SettingsStore _store = new();

    private AppSettings _settings = new();

    private Forms.NotifyIcon? _trayIcon;
    private Forms.ContextMenuStrip? _trayMenu;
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

        _appIcon = LoadApplicationIcon();
        ApplyWindowIcon();
        ConfigureTrayIcon();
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

            SetStatus("Ready. App is running in tray and listening for hotkey.", InfoBarSeverity.Informational);
        }
        catch (Exception ex)
        {
            SetStatus($"Initialization failed: {ex.Message}", InfoBarSeverity.Error);
        }
    }

    private void ConfigureTrayIcon()
    {
        _trayMenu = new Forms.ContextMenuStrip();

        var openItem = new Forms.ToolStripMenuItem("Open settings");
        openItem.Click += (_, _) => Dispatcher.Invoke(ShowSettingsWindow);

        var switchItem = new Forms.ToolStripMenuItem("Switch now");
        switchItem.Click += (_, _) => Dispatcher.Invoke(ToggleMic);

        var exitItem = new Forms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => Dispatcher.Invoke(ExitApplication);

        _trayMenu.Items.Add(openItem);
        _trayMenu.Items.Add(switchItem);
        _trayMenu.Items.Add(new Forms.ToolStripSeparator());
        _trayMenu.Items.Add(exitItem);

        _trayIcon = new Forms.NotifyIcon
        {
            Text = "Quick Mic Switcher",
            Visible = true,
            Icon = _appIcon ?? SystemIcons.Application,
            ContextMenuStrip = _trayMenu
        };

        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ShowSettingsWindow);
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

        WindowTitleBar.Header = new System.Windows.Controls.Image
        {
            Source = iconSource,
            Width = 18,
            Height = 18,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 8, 0),
            SnapsToDevicePixels = true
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
    }

    private void SaveSettings()
    {
        _settings.MicAId = ResolveSelectedMicId(MicAComboBox);
        _settings.MicBId = ResolveSelectedMicId(MicBComboBox);
        _settings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;

        _store.Save(_settings);
        ApplyStartupSetting();

        if (RegisterHotkeyFromSettings())
        {
            SetStatus("Settings saved.", InfoBarSeverity.Success);
            _trayIcon?.ShowBalloonTip(1500, "Quick Mic Switcher", "Settings saved.", Forms.ToolTipIcon.Info);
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
        _trayIcon?.ShowBalloonTip(2500, "Quick Mic Switcher", message, Forms.ToolTipIcon.Warning);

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
            _trayIcon?.ShowBalloonTip(2200, "Quick Mic Switcher", warning, Forms.ToolTipIcon.Warning);
            return;
        }

        if (_settings.MicAId == _settings.MicBId)
        {
            const string warning = "Mic A and Mic B must be different devices.";
            SetStatus(warning, InfoBarSeverity.Warning);
            _trayIcon?.ShowBalloonTip(2200, "Quick Mic Switcher", warning, Forms.ToolTipIcon.Warning);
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
            _trayIcon?.ShowBalloonTip(2600, "Quick Mic Switcher", errorMessage, Forms.ToolTipIcon.Error);
            return;
        }
        var micAExists = devices.Any(d => d.Id == _settings.MicAId);
        var micBExists = devices.Any(d => d.Id == _settings.MicBId);

        if (!micAExists || !micBExists)
        {
            const string warning = "Selected mic is no longer available. Refresh devices and choose again.";
            SetStatus(warning, InfoBarSeverity.Warning);
            _trayIcon?.ShowBalloonTip(2600, "Quick Mic Switcher", warning, Forms.ToolTipIcon.Warning);
            return;
        }

        var current = _audio.GetDefaultCaptureDeviceId();
        var target = current == _settings.MicAId ? _settings.MicBId : _settings.MicAId;

        if (string.IsNullOrWhiteSpace(target))
        {
            const string warning = "Target microphone is not set.";
            SetStatus(warning, InfoBarSeverity.Warning);
            _trayIcon?.ShowBalloonTip(2200, "Quick Mic Switcher", warning, Forms.ToolTipIcon.Warning);
            return;
        }

        try
        {
            _audio.SetDefaultCaptureDevice(target);

            var targetName = devices.FirstOrDefault(d => d.Id == target)?.Name ?? "Unknown device";

            UpdateCurrentDefaultLabel(devices);

            var successMessage = $"Switched to: {targetName}";
            SetStatus(successMessage, InfoBarSeverity.Success);
            _trayIcon?.ShowBalloonTip(1200, "Quick Mic Switcher", successMessage, Forms.ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            var errorMessage = $"Switch failed: {ex.Message}";
            SetStatus(errorMessage, InfoBarSeverity.Error);
            _trayIcon?.ShowBalloonTip(2800, "Quick Mic Switcher", errorMessage, Forms.ToolTipIcon.Error);
        }
    }

    private void UpdateCurrentDefaultLabel(IReadOnlyList<AudioDeviceInfo>? knownDevices = null)
    {
        var devices = knownDevices ?? _audio.GetCaptureDevices();
        var currentId = _audio.GetDefaultCaptureDeviceId();
        var currentName = devices.FirstOrDefault(d => d.Id == currentId)?.Name ?? "Unknown";

        CurrentDefaultText.Text = $"Current default microphone: {currentName}";
    }

    private void ShowSettingsWindow()
    {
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

        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }

        if (_appIcon != null)
        {
            _appIcon.Dispose();
            _appIcon = null;
        }

        if (_trayMenu != null)
        {
            _trayMenu.Dispose();
            _trayMenu = null;
        }
    }

    private void SetStatus(string message, InfoBarSeverity severity)
    {
        StatusInfoBar.Title = "Status";
        StatusInfoBar.Message = message;
        StatusInfoBar.Severity = severity;
        StatusInfoBar.IsOpen = true;
    }

    private void SyncMicSelectionFromUi()
    {
        var selectedMicA = ResolveSelectedMicId(MicAComboBox);
        if (!string.IsNullOrWhiteSpace(selectedMicA))
        {
            _settings.MicAId = selectedMicA;
        }

        var selectedMicB = ResolveSelectedMicId(MicBComboBox);
        if (!string.IsNullOrWhiteSpace(selectedMicB))
        {
            _settings.MicBId = selectedMicB;
        }
    }

    private static string? ResolveSelectedMicId(System.Windows.Controls.ComboBox comboBox)
    {
        if (comboBox.SelectedValue is string selectedValue && !string.IsNullOrWhiteSpace(selectedValue))
        {
            return selectedValue;
        }

        return comboBox.SelectedItem is AudioDeviceInfo device ? device.Id : null;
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
}
