namespace QuickMicSwitcher
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            lblTitle = new Label();
            lblSubtitle = new Label();

            cardDevices = new FluentCard();
            cardHotkey = new FluentCard();
            cardBehavior = new FluentCard();

            comboMicA = new FluentComboBox();
            comboMicB = new FluentComboBox();
            lblCurrentDefault = new Label();
            btnRefreshDevices = new FluentButton();
            btnSwitchNow = new FluentButton();

            txtHotkey = new TextBox();
            btnSetHotkey = new FluentButton();

            chkStartWithWindows = new FluentToggleSwitch();

            btnSave = new FluentButton();
            lblStatus = new Label();

            trayIcon = new NotifyIcon(components);
            trayMenu = new ContextMenuStrip(components);
            menuOpen = new ToolStripMenuItem();
            menuSwitchNow = new ToolStripMenuItem();
            menuSeparator = new ToolStripSeparator();
            menuExit = new ToolStripMenuItem();

            SuspendLayout();

            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = FluentTheme.HeaderFont;
            lblTitle.ForeColor = FluentTheme.TextPrimary;
            lblTitle.Location = new Point(24, 18);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(276, 43);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Quick Mic Switcher";

            // 
            // lblSubtitle
            // 
            lblSubtitle.AutoSize = true;
            lblSubtitle.Font = FluentTheme.BodyFont;
            lblSubtitle.ForeColor = FluentTheme.TextSecondary;
            lblSubtitle.Location = new Point(28, 64);
            lblSubtitle.Name = "lblSubtitle";
            lblSubtitle.Size = new Size(360, 19);
            lblSubtitle.TabIndex = 1;
            lblSubtitle.Text = "Windows 11 Fluent style panel for microphone switching";

            // 
            // cardDevices
            // 
            cardDevices.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardDevices.Location = new Point(24, 98);
            cardDevices.Name = "cardDevices";
            cardDevices.Padding = new Padding(20);
            cardDevices.Size = new Size(812, 232);
            cardDevices.TabIndex = 2;

            // 
            // cardHotkey
            // 
            cardHotkey.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardHotkey.Location = new Point(24, 344);
            cardHotkey.Name = "cardHotkey";
            cardHotkey.Padding = new Padding(20);
            cardHotkey.Size = new Size(812, 132);
            cardHotkey.TabIndex = 3;

            // 
            // cardBehavior
            // 
            cardBehavior.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cardBehavior.Location = new Point(24, 490);
            cardBehavior.Name = "cardBehavior";
            cardBehavior.Padding = new Padding(20);
            cardBehavior.Size = new Size(812, 82);
            cardBehavior.TabIndex = 4;

            // 
            // comboMicA
            // 
            comboMicA.Dock = DockStyle.Fill;
            comboMicA.FormattingEnabled = true;
            comboMicA.Margin = new Padding(0, 2, 8, 0);
            comboMicA.Name = "comboMicA";
            comboMicA.TabIndex = 0;

            // 
            // comboMicB
            // 
            comboMicB.Dock = DockStyle.Fill;
            comboMicB.FormattingEnabled = true;
            comboMicB.Margin = new Padding(8, 2, 0, 0);
            comboMicB.Name = "comboMicB";
            comboMicB.TabIndex = 1;

            // 
            // lblCurrentDefault
            // 
            lblCurrentDefault.Dock = DockStyle.Fill;
            lblCurrentDefault.Font = FluentTheme.BodyFont;
            lblCurrentDefault.ForeColor = FluentTheme.TextSecondary;
            lblCurrentDefault.Location = new Point(0, 0);
            lblCurrentDefault.Margin = new Padding(0, 10, 0, 0);
            lblCurrentDefault.Name = "lblCurrentDefault";
            lblCurrentDefault.Size = new Size(100, 26);
            lblCurrentDefault.TabIndex = 5;
            lblCurrentDefault.Text = "Current default:";
            lblCurrentDefault.TextAlign = ContentAlignment.MiddleLeft;

            // 
            // btnRefreshDevices
            // 
            btnRefreshDevices.Font = FluentTheme.StrongBodyFont;
            btnRefreshDevices.Location = new Point(0, 0);
            btnRefreshDevices.Margin = new Padding(0, 0, 10, 0);
            btnRefreshDevices.Name = "btnRefreshDevices";
            btnRefreshDevices.Size = new Size(156, 34);
            btnRefreshDevices.TabIndex = 2;
            btnRefreshDevices.Text = "Refresh devices";
            btnRefreshDevices.UseVisualStyleBackColor = false;

            // 
            // btnSwitchNow
            // 
            btnSwitchNow.Font = FluentTheme.StrongBodyFont;
            btnSwitchNow.Location = new Point(166, 0);
            btnSwitchNow.Margin = new Padding(0);
            btnSwitchNow.Name = "btnSwitchNow";
            btnSwitchNow.Size = new Size(156, 34);
            btnSwitchNow.TabIndex = 3;
            btnSwitchNow.Text = "Switch now";
            btnSwitchNow.UseVisualStyleBackColor = false;

            // 
            // txtHotkey
            // 
            txtHotkey.BackColor = FluentTheme.InputBackground;
            txtHotkey.BorderStyle = BorderStyle.FixedSingle;
            txtHotkey.Dock = DockStyle.Fill;
            txtHotkey.Font = FluentTheme.StrongBodyFont;
            txtHotkey.ForeColor = FluentTheme.TextPrimary;
            txtHotkey.Location = new Point(0, 0);
            txtHotkey.Margin = new Padding(0, 0, 10, 0);
            txtHotkey.Name = "txtHotkey";
            txtHotkey.ReadOnly = true;
            txtHotkey.Size = new Size(100, 25);
            txtHotkey.TabIndex = 4;

            // 
            // btnSetHotkey
            // 
            btnSetHotkey.Font = FluentTheme.StrongBodyFont;
            btnSetHotkey.Location = new Point(0, 0);
            btnSetHotkey.Margin = new Padding(0);
            btnSetHotkey.Name = "btnSetHotkey";
            btnSetHotkey.Size = new Size(170, 34);
            btnSetHotkey.TabIndex = 5;
            btnSetHotkey.Text = "Capture hotkey";
            btnSetHotkey.UseVisualStyleBackColor = false;

            // 
            // chkStartWithWindows
            // 
            chkStartWithWindows.Anchor = AnchorStyles.Right;
            chkStartWithWindows.Location = new Point(0, 0);
            chkStartWithWindows.Name = "chkStartWithWindows";
            chkStartWithWindows.Size = new Size(46, 24);
            chkStartWithWindows.TabIndex = 7;
            chkStartWithWindows.UseVisualStyleBackColor = true;

            // 
            // btnSave
            // 
            btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSave.Font = FluentTheme.StrongBodyFont;
            btnSave.Location = new Point(682, 576);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(154, 32);
            btnSave.TabIndex = 8;
            btnSave.Text = "Save settings";
            btnSave.UseVisualStyleBackColor = false;

            // 
            // lblStatus
            // 
            lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblStatus.Font = FluentTheme.BodyFont;
            lblStatus.ForeColor = FluentTheme.TextSecondary;
            lblStatus.Location = new Point(24, 581);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(640, 22);
            lblStatus.TabIndex = 9;
            lblStatus.Text = "Ready.";
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;

            // 
            // trayMenu
            // 
            trayMenu.ImageScalingSize = new Size(20, 20);
            trayMenu.Items.AddRange(new ToolStripItem[] { menuOpen, menuSwitchNow, menuSeparator, menuExit });
            trayMenu.Name = "trayMenu";
            trayMenu.Size = new Size(175, 76);

            // 
            // menuOpen
            // 
            menuOpen.Name = "menuOpen";
            menuOpen.Size = new Size(174, 22);
            menuOpen.Text = "Open settings";

            // 
            // menuSwitchNow
            // 
            menuSwitchNow.Name = "menuSwitchNow";
            menuSwitchNow.Size = new Size(174, 22);
            menuSwitchNow.Text = "Switch now";

            // 
            // menuSeparator
            // 
            menuSeparator.Name = "menuSeparator";
            menuSeparator.Size = new Size(171, 6);

            // 
            // menuExit
            // 
            menuExit.Name = "menuExit";
            menuExit.Size = new Size(174, 22);
            menuExit.Text = "Exit";

            // 
            // trayIcon
            // 
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Text = "QuickMicSwitcher";
            trayIcon.Visible = true;

            // ------------------------------
            // Devices card layout
            // ------------------------------
            var devicesLayout = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 5,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            devicesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            devicesLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            devicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
            devicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            devicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            devicesLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            devicesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var lblDevicesHeader = new Label
            {
                AutoSize = true,
                Font = FluentTheme.StrongBodyFont,
                ForeColor = FluentTheme.TextPrimary,
                Text = "Microphone pairing",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0)
            };

            var lblMicATitle = new Label
            {
                AutoSize = true,
                Font = FluentTheme.BodyFont,
                ForeColor = FluentTheme.TextSecondary,
                Text = "Mic A",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0)
            };

            var lblMicBTitle = new Label
            {
                AutoSize = true,
                Font = FluentTheme.BodyFont,
                ForeColor = FluentTheme.TextSecondary,
                Text = "Mic B",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0)
            };

            var devicesActionBar = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Left,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 8, 0, 0),
                WrapContents = false,
                BackColor = Color.Transparent
            };
            devicesActionBar.Controls.Add(btnRefreshDevices);
            devicesActionBar.Controls.Add(btnSwitchNow);

            devicesLayout.Controls.Add(lblDevicesHeader, 0, 0);
            devicesLayout.SetColumnSpan(lblDevicesHeader, 2);

            devicesLayout.Controls.Add(lblMicATitle, 0, 1);
            devicesLayout.Controls.Add(lblMicBTitle, 1, 1);

            devicesLayout.Controls.Add(comboMicA, 0, 2);
            devicesLayout.Controls.Add(comboMicB, 1, 2);

            devicesLayout.Controls.Add(devicesActionBar, 0, 3);
            devicesLayout.SetColumnSpan(devicesActionBar, 2);

            devicesLayout.Controls.Add(lblCurrentDefault, 0, 4);
            devicesLayout.SetColumnSpan(lblCurrentDefault, 2);

            cardDevices.Controls.Add(devicesLayout);

            // ------------------------------
            // Hotkey card layout
            // ------------------------------
            var hotkeyLayout = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 3,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            hotkeyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            hotkeyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180f));
            hotkeyLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
            hotkeyLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            hotkeyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var lblHotkeyHeader = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = FluentTheme.StrongBodyFont,
                ForeColor = FluentTheme.TextPrimary,
                Margin = new Padding(0),
                Text = "Global hotkey",
                TextAlign = ContentAlignment.MiddleLeft
            };

            var lblHotkeyHint = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = FluentTheme.BodyFont,
                ForeColor = FluentTheme.TextMuted,
                Margin = new Padding(0, 8, 0, 0),
                Text = "Tip: Ctrl+Alt+M works well for most keyboards and mouse macros.",
                TextAlign = ContentAlignment.MiddleLeft
            };

            hotkeyLayout.Controls.Add(lblHotkeyHeader, 0, 0);
            hotkeyLayout.SetColumnSpan(lblHotkeyHeader, 2);

            hotkeyLayout.Controls.Add(txtHotkey, 0, 1);
            hotkeyLayout.Controls.Add(btnSetHotkey, 1, 1);

            hotkeyLayout.Controls.Add(lblHotkeyHint, 0, 2);
            hotkeyLayout.SetColumnSpan(lblHotkeyHint, 2);

            cardHotkey.Controls.Add(hotkeyLayout);

            // ------------------------------
            // Behavior card layout
            // ------------------------------
            var behaviorLayout = new TableLayoutPanel
            {
                ColumnCount = 2,
                RowCount = 2,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            behaviorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            behaviorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64f));
            behaviorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
            behaviorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var lblStartupHeader = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = FluentTheme.StrongBodyFont,
                ForeColor = FluentTheme.TextPrimary,
                Margin = new Padding(0),
                Text = "Run on startup",
                TextAlign = ContentAlignment.MiddleLeft
            };

            var lblStartupHint = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = FluentTheme.BodyFont,
                ForeColor = FluentTheme.TextMuted,
                Margin = new Padding(0, 0, 0, 0),
                Text = "Keep Quick Mic Switcher active after sign in.",
                TextAlign = ContentAlignment.MiddleLeft
            };

            behaviorLayout.Controls.Add(lblStartupHeader, 0, 0);
            behaviorLayout.Controls.Add(chkStartWithWindows, 1, 0);
            behaviorLayout.SetRowSpan(chkStartWithWindows, 2);
            behaviorLayout.Controls.Add(lblStartupHint, 0, 1);

            cardBehavior.Controls.Add(behaviorLayout);

            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = FluentTheme.WindowBackground;
            ClientSize = new Size(860, 620);
            Controls.Add(lblStatus);
            Controls.Add(btnSave);
            Controls.Add(cardBehavior);
            Controls.Add(cardHotkey);
            Controls.Add(cardDevices);
            Controls.Add(lblSubtitle);
            Controls.Add(lblTitle);
            Font = FluentTheme.BodyFont;
            ForeColor = FluentTheme.TextPrimary;
            MinimumSize = new Size(760, 620);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Quick Mic Switcher";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private FluentCard cardDevices;
        private FluentCard cardHotkey;
        private FluentCard cardBehavior;

        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblCurrentDefault;

        private FluentComboBox comboMicA;
        private FluentComboBox comboMicB;

        private FluentButton btnRefreshDevices;
        private FluentButton btnSwitchNow;
        private FluentButton btnSetHotkey;
        private FluentButton btnSave;

        private TextBox txtHotkey;
        private FluentToggleSwitch chkStartWithWindows;

        private Label lblStatus;

        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem menuOpen;
        private ToolStripMenuItem menuSwitchNow;
        private ToolStripSeparator menuSeparator;
        private ToolStripMenuItem menuExit;
    }
}
