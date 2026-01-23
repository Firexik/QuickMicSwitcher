using QuickMicSwitcher;
using System;
using System.Windows.Forms;

namespace QuickMicSwitcher;

public sealed class HotkeyCaptureForm : Form
{
    public int Modifiers { get; private set; }
    public int Key { get; private set; }

    private readonly Label _lbl = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
        Text = "Stiskni kombinaci (např. Ctrl+Alt+M)\nEsc = zrušit"
    };

    public HotkeyCaptureForm()
    {
        Text = "Set hotkey";
        Width = 360;
        Height = 140;
        KeyPreview = true;
        Controls.Add(_lbl);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return; }

            int mods = 0;
            if (e.Control) mods |= HotkeyMod.CTRL;
            if (e.Alt) mods |= HotkeyMod.ALT;
            if (e.Shift) mods |= HotkeyMod.SHIFT;

            // Win key se ve WinForms blbě chytá; když ho chceš, řeší se to nízkoúrovňovým hookem.
            // Pro G502 macro typicky stačí Ctrl/Alt/Shift.

            // Ignoruj čistě modifier
            if (e.KeyCode is Keys.ControlKey or Keys.Menu or Keys.ShiftKey) return;

            Modifiers = mods;
            Key = (int)e.KeyCode;
            DialogResult = DialogResult.OK;
            Close();
        };
    }
}
