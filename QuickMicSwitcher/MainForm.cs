using QuickMicSwitcher;
using System;
using System.Linq;
using System.Windows.Forms;

namespace QuickMicSwitcher;

public partial class MainForm : Form
{
    private const int HOTKEY_ID = 0xBEEF;

    private readonly AudioDeviceService _audio = new();
    private readonly SettingsStore _store = new();
    private AppSettings _settings = new();

    public MainForm()
    {
        InitializeComponent();

        // Tray
        trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, __) => ShowSettings();

        Load += (_, __) => Init();
        FormClosing += (_, e) =>
        {
            // Nezavírej úplně – jen schovej do tray
            e.Cancel = true;
            Hide();
        };

        btnRefreshDevices.Click += (_, __) => RefreshDevices();
        btnSave.Click += (_, __) => SaveSettings();
        btnSetHotkey.Click += (_, __) => CaptureHotkey();
    }

    private void Init()
    {
        _settings = _store.Load();
        RefreshDevices();
        ApplySettingsToUi();
        ApplyStartupSetting();
        RegisterHotkeyFromSettings();
        UpdateCurrentDefaultLabel();
    }

    private void RefreshDevices()
    {
        var devices = _audio.GetCaptureDevices();

        comboMicA.DataSource = devices.ToList();
        comboMicA.DisplayMember = "Name";
        comboMicA.ValueMember = "Id";

        comboMicB.DataSource = devices.ToList();
        comboMicB.DisplayMember = "Name";
        comboMicB.ValueMember = "Id";

        // Re-select saved
        if (!string.IsNullOrWhiteSpace(_settings.MicAId))
            comboMicA.SelectedValue = _settings.MicAId;
        if (!string.IsNullOrWhiteSpace(_settings.MicBId))
            comboMicB.SelectedValue = _settings.MicBId;

        UpdateCurrentDefaultLabel();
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
        RegisterHotkeyFromSettings();

        trayIcon.ShowBalloonTip(1500, "MicQuickSwitch", "Settings saved.", ToolTipIcon.Info);
    }

    private void ApplyStartupSetting()
    {
        StartupManager.SetEnabled(_settings.StartWithWindows);
    }

    private void RegisterHotkeyFromSettings()
    {
        // Re-register
        NativeHotkey.UnregisterHotKey(Handle, HOTKEY_ID);
        NativeHotkey.RegisterHotKey(Handle, HOTKEY_ID, _settings.HotkeyModifiers, _settings.HotkeyKey);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeHotkey.WM_HOTKEY && (int)m.WParam == HOTKEY_ID)
        {
            ToggleMic();
        }
        base.WndProc(ref m);
    }

    private void ToggleMic()
    {
        if (string.IsNullOrWhiteSpace(_settings.MicAId) || string.IsNullOrWhiteSpace(_settings.MicBId))
        {
            trayIcon.ShowBalloonTip(2000, "MicQuickSwitch", "Nastav Mic A i Mic B.", ToolTipIcon.Warning);
            return;
        }

        var current = _audio.GetDefaultCaptureDeviceId();
        var target = current == _settings.MicAId ? _settings.MicBId : _settings.MicAId;

        try
        {
            _audio.SetDefaultCaptureDevice(target!);
            UpdateCurrentDefaultLabel();
            trayIcon.ShowBalloonTip(1200, "MicQuickSwitch", "Přepnuto.", ToolTipIcon.Info);
        }
        catch (Exception ex)
        {
            trayIcon.ShowBalloonTip(2500, "MicQuickSwitch", $"Chyba při přepnutí: {ex.Message}", ToolTipIcon.Error);
        }
    }

    private void UpdateCurrentDefaultLabel()
    {
        var currentId = _audio.GetDefaultCaptureDeviceId();
        var currentName = _audio.GetCaptureDevices().FirstOrDefault(d => d.Id == currentId)?.Name ?? "(unknown)";
        lblCurrentDefault.Text = $"Current default: {currentName}";
    }

    private void ShowSettings()
    {
        Show();
        WindowState = FormWindowState.Normal;
        BringToFront();
        Activate();
    }

    private void CaptureHotkey()
    {
        using var dlg = new HotkeyCaptureForm();
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _settings.HotkeyModifiers = dlg.Modifiers;
            _settings.HotkeyKey = dlg.Key;

            txtHotkey.Text = FormatHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey);
            RegisterHotkeyFromSettings();
        }
    }

    private static string FormatHotkey(int mods, int key)
    {
        string s = "";
        if ((mods & HotkeyMod.CTRL) != 0) s += "Ctrl+";
        if ((mods & HotkeyMod.ALT) != 0) s += "Alt+";
        if ((mods & HotkeyMod.SHIFT) != 0) s += "Shift+";
        if ((mods & HotkeyMod.WIN) != 0) s += "Win+";
        s += ((Keys)key).ToString();
        return s;
    }
}
