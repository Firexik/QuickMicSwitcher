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
            comboMicA = new ComboBox();
            comboMicB = new ComboBox();
            lblCurrentDefault = new Label();
            btnRefreshDevices = new Button();
            txtHotkey = new TextBox();
            btnSetHotkey = new Button();
            btnSave = new Button();
            chkStartWithWindows = new CheckBox();
            trayIcon = new NotifyIcon(components);
            SuspendLayout();
            // 
            // comboMicA
            // 
            comboMicA.FormattingEnabled = true;
            comboMicA.Location = new Point(12, 12);
            comboMicA.Name = "comboMicA";
            comboMicA.Size = new Size(121, 23);
            comboMicA.TabIndex = 0;
            // 
            // comboMicB
            // 
            comboMicB.FormattingEnabled = true;
            comboMicB.Location = new Point(12, 41);
            comboMicB.Name = "comboMicB";
            comboMicB.Size = new Size(121, 23);
            comboMicB.TabIndex = 1;
            // 
            // lblCurrentDefault
            // 
            lblCurrentDefault.AutoSize = true;
            lblCurrentDefault.Location = new Point(12, 67);
            lblCurrentDefault.Name = "lblCurrentDefault";
            lblCurrentDefault.Size = new Size(98, 15);
            lblCurrentDefault.TabIndex = 2;
            lblCurrentDefault.Text = "lblCurrentDefault";
            // 
            // btnRefreshDevices
            // 
            btnRefreshDevices.Location = new Point(12, 85);
            btnRefreshDevices.Name = "btnRefreshDevices";
            btnRefreshDevices.Size = new Size(75, 23);
            btnRefreshDevices.TabIndex = 3;
            btnRefreshDevices.Text = "btnRefreshDevices";
            btnRefreshDevices.UseVisualStyleBackColor = true;
            // 
            // txtHotkey
            // 
            txtHotkey.Location = new Point(12, 114);
            txtHotkey.Name = "txtHotkey";
            txtHotkey.Size = new Size(100, 23);
            txtHotkey.TabIndex = 4;
            // 
            // btnSetHotkey
            // 
            btnSetHotkey.Location = new Point(12, 143);
            btnSetHotkey.Name = "btnSetHotkey";
            btnSetHotkey.Size = new Size(75, 23);
            btnSetHotkey.TabIndex = 5;
            btnSetHotkey.Text = "btnSetHotkey";
            btnSetHotkey.UseVisualStyleBackColor = true;
            // 
            // btnSave
            // 
            btnSave.Location = new Point(12, 172);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(75, 23);
            btnSave.TabIndex = 6;
            btnSave.Text = "btnSave";
            btnSave.UseVisualStyleBackColor = true;
            // 
            // chkStartWithWindows
            // 
            chkStartWithWindows.AutoSize = true;
            chkStartWithWindows.Location = new Point(12, 201);
            chkStartWithWindows.Name = "chkStartWithWindows";
            chkStartWithWindows.Size = new Size(143, 19);
            chkStartWithWindows.TabIndex = 7;
            chkStartWithWindows.Text = "chkStartWithWindows";
            chkStartWithWindows.UseVisualStyleBackColor = true;
            // 
            // trayIcon
            // 
            trayIcon.Text = "MicQuickSwitch";
            trayIcon.Visible = true;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(chkStartWithWindows);
            Controls.Add(btnSave);
            Controls.Add(btnSetHotkey);
            Controls.Add(txtHotkey);
            Controls.Add(btnRefreshDevices);
            Controls.Add(lblCurrentDefault);
            Controls.Add(comboMicB);
            Controls.Add(comboMicA);
            Name = "MainForm";
            Text = "Quick Mic Switcher";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private ComboBox comboMicA;
        private ComboBox comboMicB;
        private Label lblCurrentDefault;
        private Button btnRefreshDevices;
        private TextBox txtHotkey;
        private Button btnSetHotkey;
        private Button btnSave;
        private CheckBox chkStartWithWindows;
        private NotifyIcon trayIcon;
    }
}
