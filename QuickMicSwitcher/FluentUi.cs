using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QuickMicSwitcher;

internal static class FluentTheme
{
    public static readonly Color WindowBackground = Color.FromArgb(17, 20, 26);
    public static readonly Color CardBackground = Color.FromArgb(175, 36, 42, 54);
    public static readonly Color CardBorder = Color.FromArgb(88, 255, 255, 255);
    public static readonly Color InputBackground = Color.FromArgb(205, 20, 24, 31);

    public static readonly Color Accent = Color.FromArgb(76, 157, 255);
    public static readonly Color AccentHover = Color.FromArgb(98, 171, 255);
    public static readonly Color AccentPressed = Color.FromArgb(61, 133, 236);

    public static readonly Color TextPrimary = Color.FromArgb(244, 247, 255);
    public static readonly Color TextSecondary = Color.FromArgb(175, 189, 209);
    public static readonly Color TextMuted = Color.FromArgb(142, 157, 177);

    public static readonly Color Success = Color.FromArgb(104, 220, 146);
    public static readonly Color Error = Color.FromArgb(255, 126, 126);

    public static readonly Font HeaderFont = CreateFont("Segoe UI Variable Display", 24f, FontStyle.Bold);
    public static readonly Font BodyFont = CreateFont("Segoe UI Variable Text", 10f, FontStyle.Regular);
    public static readonly Font StrongBodyFont = CreateFont("Segoe UI Variable Text", 10f, FontStyle.Bold);

    private static Font CreateFont(string family, float size, FontStyle style)
    {
        try
        {
            return new Font(family, size, style, GraphicsUnit.Point);
        }
        catch
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }
    }
}

internal enum FluentButtonStyle
{
    Accent,
    Secondary,
    Ghost
}

internal static class FluentDrawing
{
    public static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var safeRadius = Math.Max(1, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2));
        var diameter = safeRadius * 2;

        var arc = new Rectangle(bounds.X, bounds.Y, diameter, diameter);
        path.AddArc(arc, 180, 90);

        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);

        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);

        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);

        path.CloseFigure();
        return path;
    }

    public static Color Blend(Color baseColor, Color targetColor, float amount)
    {
        var safeAmount = Math.Clamp(amount, 0f, 1f);

        var r = (int)(baseColor.R + ((targetColor.R - baseColor.R) * safeAmount));
        var g = (int)(baseColor.G + ((targetColor.G - baseColor.G) * safeAmount));
        var b = (int)(baseColor.B + ((targetColor.B - baseColor.B) * safeAmount));

        return Color.FromArgb(baseColor.A, r, g, b);
    }
}

internal sealed class FluentCard : Panel
{
    private int _cornerRadius = 16;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius
    {
        get => _cornerRadius;
        set
        {
            _cornerRadius = Math.Max(2, value);
            UpdateRegion();
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = FluentTheme.CardBackground;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color StrokeColor { get; set; } = FluentTheme.CardBorder;

    public FluentCard()
    {
        BackColor = Color.Transparent;
        Padding = new Padding(18);
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        UpdateRegion();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        using var path = FluentDrawing.CreateRoundedRectangle(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        using var stroke = new Pen(StrokeColor, 1f);

        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(stroke, path);
    }

    private void UpdateRegion()
    {
        if (Width <= 0 || Height <= 0)
        {
            return;
        }

        using var path = FluentDrawing.CreateRoundedRectangle(new Rectangle(0, 0, Width, Height), CornerRadius);
        var previousRegion = Region;
        Region = new Region(path);
        previousRegion?.Dispose();
    }
}

internal sealed class FluentButton : Button
{
    private bool _hovered;
    private bool _pressed;

    private FluentButtonStyle _style = FluentButtonStyle.Secondary;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public FluentButtonStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 10;

    public FluentButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        TabStop = true;
        Cursor = Cursors.Hand;
        Font = FluentTheme.StrongBodyFont;
        ForeColor = FluentTheme.TextPrimary;
        BackColor = Color.Transparent;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        base.OnMouseDown(mevent);
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        base.OnMouseUp(mevent);
        _pressed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        ResolvePalette(out var background, out var border, out var textColor);

        using var path = FluentDrawing.CreateRoundedRectangle(rect, CornerRadius);
        using var fill = new SolidBrush(background);
        using var stroke = new Pen(border, 1f);

        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(stroke, path);

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            rect,
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

        if (Focused && ShowFocusCues)
        {
            var focusRect = Rectangle.Inflate(rect, -4, -4);
            ControlPaint.DrawFocusRectangle(e.Graphics, focusRect, textColor, Color.Transparent);
        }
    }

    private void ResolvePalette(out Color background, out Color border, out Color textColor)
    {
        textColor = Enabled ? FluentTheme.TextPrimary : FluentTheme.TextMuted;

        if (!Enabled)
        {
            background = Color.FromArgb(100, 48, 56, 67);
            border = Color.FromArgb(90, 73, 83, 99);
            return;
        }

        switch (Style)
        {
            case FluentButtonStyle.Accent:
            {
                background = FluentTheme.Accent;
                border = FluentDrawing.Blend(FluentTheme.Accent, Color.White, 0.28f);
                textColor = Color.White;
                if (_hovered)
                {
                    background = FluentTheme.AccentHover;
                }

                if (_pressed)
                {
                    background = FluentTheme.AccentPressed;
                }

                return;
            }

            case FluentButtonStyle.Ghost:
            {
                background = _pressed
                    ? Color.FromArgb(76, 255, 255, 255)
                    : _hovered
                        ? Color.FromArgb(52, 255, 255, 255)
                        : Color.FromArgb(12, 255, 255, 255);
                border = Color.FromArgb(84, 255, 255, 255);
                return;
            }

            default:
            {
                background = _pressed
                    ? Color.FromArgb(210, 56, 65, 80)
                    : _hovered
                        ? Color.FromArgb(210, 64, 75, 93)
                        : Color.FromArgb(190, 48, 56, 70);
                border = Color.FromArgb(95, 255, 255, 255);
                return;
            }
        }
    }
}

internal sealed class FluentComboBox : ComboBox
{
    public FluentComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        DropDownStyle = ComboBoxStyle.DropDownList;
        IntegralHeight = false;
        ItemHeight = 32;
        Font = FluentTheme.BodyFont;
        BackColor = FluentTheme.InputBackground;
        ForeColor = FluentTheme.TextPrimary;
        FlatStyle = FlatStyle.Flat;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        e.DrawBackground();

        var bounds = e.Bounds;
        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

        var background = selected
            ? Color.FromArgb(220, 55, 75, 108)
            : FluentTheme.InputBackground;

        using var backgroundBrush = new SolidBrush(background);
        e.Graphics.FillRectangle(backgroundBrush, bounds);

        if (e.Index >= 0 && e.Index < Items.Count)
        {
            var itemText = GetItemText(Items[e.Index]);
            var textRect = Rectangle.Inflate(bounds, -10, -2);
            TextRenderer.DrawText(
                e.Graphics,
                itemText,
                Font,
                textRect,
                FluentTheme.TextPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }

        e.DrawFocusRectangle();
    }
}

internal sealed class FluentToggleSwitch : CheckBox
{
    private bool _hovered;

    public FluentToggleSwitch()
    {
        AutoSize = false;
        Size = new Size(46, 24);
        MinimumSize = new Size(46, 24);
        Cursor = Cursors.Hand;
        TabStop = true;
        Text = string.Empty;

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (rect.Width <= 0 || rect.Height <= 0)
        {
            return;
        }

        var trackColor = Checked
            ? FluentTheme.Accent
            : Color.FromArgb(170, 84, 94, 112);

        if (_hovered)
        {
            trackColor = FluentDrawing.Blend(trackColor, Color.White, 0.12f);
        }

        using var path = FluentDrawing.CreateRoundedRectangle(rect, rect.Height / 2);
        using var fill = new SolidBrush(trackColor);
        using var stroke = new Pen(Color.FromArgb(100, 255, 255, 255), 1f);

        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(stroke, path);

        var knobSize = Math.Max(10, Height - 8);
        var knobX = Checked ? Width - knobSize - 4 : 4;
        var knobRect = new Rectangle(knobX, 4, knobSize, knobSize);

        using var knobBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(knobBrush, knobRect);
        using var knobStroke = new Pen(Color.FromArgb(70, 15, 15, 15), 1f);
        e.Graphics.DrawEllipse(knobStroke, knobRect);
    }
}

internal static class WindowMaterial
{
    private const int DwmaUseImmersiveDarkMode = 20;
    private const int DwmaWindowCornerPreference = 33;
    private const int DwmaSystemBackdropType = 38;

    private const int DwmwcpRound = 2;
    private const int DwmSbtMainWindow = 2;
    private const int DwmSbtTransientWindow = 3;

    public static void Apply(Form form, bool transientBackdrop = false)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        form.HandleCreated += (_, _) => TryApplyAttributes(form.Handle, transientBackdrop);

        if (form.IsHandleCreated)
        {
            TryApplyAttributes(form.Handle, transientBackdrop);
        }
    }

    private static void TryApplyAttributes(IntPtr hwnd, bool transientBackdrop)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        {
            return;
        }

        var darkMode = 1;
        _ = DwmSetWindowAttribute(hwnd, DwmaUseImmersiveDarkMode, ref darkMode, sizeof(int));

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        var cornerPreference = DwmwcpRound;
        _ = DwmSetWindowAttribute(hwnd, DwmaWindowCornerPreference, ref cornerPreference, sizeof(int));

        var backdrop = transientBackdrop ? DwmSbtTransientWindow : DwmSbtMainWindow;
        _ = DwmSetWindowAttribute(hwnd, DwmaSystemBackdropType, ref backdrop, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
}
