using System;
using System.Windows.Forms;

namespace QuickMicSwitcher;

public sealed class HotkeyCaptureForm : Form
{
    public int Modifiers { get; private set; }
    public int Key { get; private set; }

    private readonly Label _lblInstruction = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = FluentTheme.StrongBodyFont,
        ForeColor = FluentTheme.TextPrimary,
        Margin = new Padding(0),
        Text = "Press a key combination",
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly Label _lblHint = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = FluentTheme.BodyFont,
        ForeColor = FluentTheme.TextSecondary,
        Margin = new Padding(0, 6, 0, 0),
        Text = "Example: Ctrl+Alt+M | Esc = cancel",
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly Label _lblWinHint = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = FluentTheme.BodyFont,
        ForeColor = FluentTheme.TextMuted,
        Margin = new Padding(0, 10, 0, 0),
        Text = "Win key capture is limited in pure WinForms mode.",
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly FluentButton _btnCancel = new()
    {
        Anchor = AnchorStyles.Right,
        CornerRadius = 10,
        Style = FluentButtonStyle.Secondary,
        Text = "Cancel",
        Width = 120,
        Height = 34,
        Margin = new Padding(0)
    };

    public HotkeyCaptureForm()
    {
        Text = "Set hotkey";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(500, 210);
        BackColor = FluentTheme.WindowBackground;
        Font = FluentTheme.BodyFont;
        ForeColor = FluentTheme.TextPrimary;
        KeyPreview = true;

        WindowMaterial.Apply(this, transientBackdrop: true);

        var card = new FluentCard
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22),
            CornerRadius = 16
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 4,
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));

        layout.Controls.Add(_lblInstruction, 0, 0);
        layout.Controls.Add(_lblHint, 0, 1);
        layout.Controls.Add(_lblWinHint, 0, 2);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Margin = new Padding(0),
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        buttonPanel.Controls.Add(_btnCancel);
        layout.Controls.Add(buttonPanel, 0, 3);

        card.Controls.Add(layout);
        Controls.Add(card);

        _btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        KeyDown += OnHotkeyCapture;
    }

    private void OnHotkeyCapture(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;

        if (e.KeyCode == Keys.Escape)
        {
            DialogResult = DialogResult.Cancel;
            Close();
            return;
        }

        var mods = 0;

        if (e.Control)
        {
            mods |= HotkeyMod.CTRL;
        }

        if (e.Alt)
        {
            mods |= HotkeyMod.ALT;
        }

        if (e.Shift)
        {
            mods |= HotkeyMod.SHIFT;
        }

        if (e.KeyCode is Keys.ControlKey or Keys.Menu or Keys.ShiftKey)
        {
            return;
        }

        Modifiers = mods;
        Key = (int)e.KeyCode;

        DialogResult = DialogResult.OK;
        Close();
    }
}
