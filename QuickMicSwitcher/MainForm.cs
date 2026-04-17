using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QuickMicSwitcher;

public partial class MainForm : Form
{
    private const int HotkeyId = 0xBEEF;

    private readonly AudioDeviceService _audio = new();
    private readonly SettingsStore _store = new();

    private AppSettings _settings = new();
    private bool _allowExit;

    public MainForm()
    {
        InitializeComponent();

        ConfigureFluentVisuals();
        WindowMaterial.Apply(this);
        ConfigureTray();

        Load += (_, _) => Init();
        Resize += (_, _) => HandleMinimizeToTray();
        FormClosing += OnMainFormClosing;

        btnRefreshDevices.Click += (_, _) => RefreshDevices();
        btnSwitchNow.Click += (_, _) => ToggleMic();
        btnSave.Click += (_, _) => SaveSettings();
        btnSetHotkey.Click += (_, _) => CaptureHotkey();
    }

    private void ConfigureFluentVisuals()
    {
        cardDevices.CornerRadius = 18;
        cardHotkey.CornerRadius = 18;
        cardBehavior.CornerRadius = 18;

        btnRefreshDevices.CornerRadius = 10;
        btnRefreshDevices.Style = FluentButtonStyle.Secondary;

        btnSwitchNow.CornerRadius = 10;
        btnSwitchNow.Style = FluentButtonStyle.Accent;

        btnSetHotkey.CornerRadius = 10;
        btnSetHotkey.Style = FluentButtonStyle.Secondary;

        btnSave.CornerRadius = 10;
        btnSave.Style = FluentButtonStyle.Accent;
    }

    private void ConfigureTray()
    {
        trayIcon.Icon = SystemIcons.Application;
        trayIcon.Visible = true;

        trayIcon.DoubleClick += (_, _) => ShowSettings();
        menuOpen.Click += (_, _) => ShowSettings();
        menuSwitchNow.Click += (_, _) => ToggleMic();
        menuExit.Click += (_, _) => ExitApplication();
    }

    private void Init()
    {
        _settings = _store.Load();

        RefreshDevices();
        ApplySettingsToUi();
        ApplyStartupSetting();
        RegisterHotkeyFromSettings();
        UpdateCurrentDefaultLabel();

        SetStatus("Ready. App is running in tray and listening for hotkey.");
    }

    private void RefreshDevices()
    {
        var devices = _audio.GetCaptureDevices();

        comboMicA.DataSource = devices.ToList();
        comboMicA.DisplayMember = nameof(AudioDeviceInfo.Name);
        comboMicA.ValueMember = nameof(AudioDeviceInfo.Id);

        comboMicB.DataSource = devices.ToList();
        comboMicB.DisplayMember = nameof(AudioDeviceInfo.Name);
        comboMicB.ValueMember = nameof(AudioDeviceInfo.Id);

        if (!string.IsNullOrWhiteSpace(_settings.MicAId) && devices.Any(d => d.Id == _settings.MicAId))
        {
            comboMicA.SelectedValue = _settings.MicAId;
        }

        if (!string.IsNullOrWhiteSpace(_settings.MicBId) && devices.Any(d => d.Id == _settings.MicBId))
        {
            comboMicB.SelectedValue = _settings.MicBId;
        }

        UpdateCurrentDefaultLabel(devices);

        if (devices.Count == 0)
        {
            SetStatus("No active microphone found. Connect one and refresh.", isError: true);
            return;
        }

        SetStatus($"Loaded {devices.Count} input devices.");
    }

    private void ApplySettingsToUi()
    {
        chkStartWithWindows.Checked = _settings.StartWithWindows;
        txtHotkey.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
    }

    private void SaveSettings()
    {
        _settings.MicAId = comboMicA.SelectedValue as string;
        _settings.MicBId = comboMicB.SelectedValue as string;
        _settings.StartWithWindows = chkStartWithWindows.Checked;

        _store.Save(_settings);
        ApplyStartupSetting();

        if (RegisterHotkeyFromSettings())
        {
            SetStatus("Settings saved.");
            trayIcon.ShowBalloonTip(1500, "Quick Mic Switcher", "Settings saved.", ToolTipIcon.Info);
        }
    }

    private void ApplyStartupSetting()
    {
        StartupManager.SetEnabled(_settings.StartWithWindows);
    }

    private bool RegisterHotkeyFromSettings()
    {
        NativeHotkey.UnregisterHotKey(Handle, HotkeyId);

        var registered = NativeHotkey.RegisterHotKey(Handle, HotkeyId, _settings.HotkeyModifiers, _settings.HotkeyKey);
        if (registered)
        {
            return true;
        }

        var error = Marshal.GetLastWin32Error();
        var message = $"Hotkey registration failed (Win32: {error}). Try a different key combination.";
        SetStatus(message, isError: true);
        trayIcon.ShowBalloonTip(2500, "Quick Mic Switcher", message, ToolTipIcon.Warning);
        return false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeHotkey.WM_HOTKEY && (int)m.WParam == HotkeyId)
        {
            ToggleMic();
        }

        base.WndProc(ref m);
    }

    private void ToggleMic()
    {
        if (string.IsNullOrWhiteSpace(_settings.MicAId) || string.IsNullOrWhiteSpace(_settings.MicBId))
        {
            const string warning = "Please select both Mic A and Mic B first.";
            SetStatus(warning, isError: true);
            trayIcon.ShowBalloonTip(2200, "Quick Mic Switcher", warning, ToolTipIcon.Warning);
            return;
        }

        var current = _audio.GetDefaultCaptureDeviceId();
        var target = current == _settings.MicAId ? _settings.MicBId : _settings.MicAId;

        if (string.IsNullOrWhiteSpace(target))
        {
            const string warning = "Target microphone is not set.";
            SetStatus(warning, isError: true);
            trayIcon.ShowBalloonTip(2200, "Quick Mic Switcher", warning, ToolTipIcon.Warning);
            return;
        }

        try
        {
            _audio.SetDefaultCaptureDevice(target);

            var devices = _audio.GetCaptureDevices();
            var targetName = devices.FirstOrDefault(d => d.Id == target)?.Name ?? "Unknown device";

            UpdateCurrentDefaultLabel(devices);
            SetStatus($"Switched to: {targetName}", isSuccess: true);

            trayIcon.ShowBalloonTip(1200, "Quick Mic Switcher", $"Switched to: {targetName}", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            var error = $"Switch failed: {ex.Message}";
            SetStatus(error, isError: true);
            trayIcon.ShowBalloonTip(3000, "Quick Mic Switcher", error, ToolTipIcon.Error);
        }
    }

    private void UpdateCurrentDefaultLabel(System.Collections.Generic.IReadOnlyList<AudioDeviceInfo>? knownDevices = null)
    {
        var devices = knownDevices ?? _audio.GetCaptureDevices();
        var currentId = _audio.GetDefaultCaptureDeviceId();
        var currentName = devices.FirstOrDefault(d => d.Id == currentId)?.Name ?? "Unknown";

        lblCurrentDefault.Text = $"Current default microphone: {currentName}";
    }

    private void ShowSettings()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
        {
            WindowState = FormWindowState.Normal;
        }

        BringToFront();
        Activate();
    }

    private void CaptureHotkey()
    {
        using var dialog = new HotkeyCaptureForm();
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _settings.HotkeyModifiers = dialog.Modifiers;
        _settings.HotkeyKey = dialog.Key;

        txtHotkey.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);

        if (RegisterHotkeyFromSettings())
        {
            SetStatus($"Captured hotkey: {txtHotkey.Text}");
        }
    }

    private static string FormatHotkey(int mods, int key)
    {
        if (key <= 0)
        {
            return "Not set";
        }

        string hotkey = string.Empty;

        if ((mods & HotkeyMod.CTRL) != 0)
        {
            hotkey += "Ctrl+";
        }

        if ((mods & HotkeyMod.ALT) != 0)
        {
            hotkey += "Alt+";
        }

        if ((mods & HotkeyMod.SHIFT) != 0)
        {
            hotkey += "Shift+";
        }

        if ((mods & HotkeyMod.WIN) != 0)
        {
            hotkey += "Win+";
        }

        hotkey += ((Keys)key).ToString();
        return hotkey;
    }

    private void HandleMinimizeToTray()
    {
        if (WindowState != FormWindowState.Minimized)
        {
            return;
        }

        Hide();
        SetStatus("Window hidden to tray.");
    }

    private void OnMainFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            SetStatus("Window hidden. Use tray icon to reopen.");
            return;
        }

        NativeHotkey.UnregisterHotKey(Handle, HotkeyId);
        trayIcon.Visible = false;
    }

    private void ExitApplication()
    {
        _allowExit = true;
        Close();
    }

    private void SetStatus(string message, bool isError = false, bool isSuccess = false)
    {
        lblStatus.Text = message;

        if (isError)
        {
            lblStatus.ForeColor = FluentTheme.Error;
            return;
        }

        lblStatus.ForeColor = isSuccess ? FluentTheme.Success : FluentTheme.TextSecondary;
    }
}
