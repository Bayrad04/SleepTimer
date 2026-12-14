using System.Runtime.InteropServices;
using System.Diagnostics;

namespace SleepTimer
{
    public partial class Form1 : Form
    {
        private bool isExiting = false;
        private bool allowVisible = false;
        private System.Windows.Forms.Timer countdownTimer = new System.Windows.Forms.Timer();
        private TimeSpan remainingTime;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2; // Standard rounded corners

        public Form1()
        {
            InitializeComponent();
            SetupSleepTimer();

            // 1. Remove the classic title bar and borders
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(32, 32, 32); // Windows 11 Dark Mode surface
            this.ForeColor = Color.White;
            this.Padding = new Padding(16);

            // 2. Apply Windows 11 native rounded corners & shadow
            int preference = DWMWCP_ROUND;
            DwmSetWindowAttribute(this.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));

            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.Size = new Size(400, 320);



        }

        private void SetupSleepTimer()
        {
            comboBox1.SelectedIndex = 0; // Default to 30 minutes
            radioButton1.Checked = true;        // Default to Sleep

            StyleButtonByState(button2, Color.FromArgb(255, 255, 255), Color.FromArgb(65, 65, 65)); // Blue when enabled, dim gray when disabled
            StyleButtonByState(button3, Color.FromArgb(255, 255, 255), Color.FromArgb(65, 65, 65)); // Red when enabled, dim gray when disabled
            button3.Enabled = false;

            Color accent = Color.FromArgb(255, 255, 255);
            Color normalBorder = Color.FromArgb(150, 150, 150);
            Color disabledBorder = Color.FromArgb(55, 55, 55);

            StyleToggleRadioButton(radioButton1, accent, normalBorder, disabledBorder);
            StyleToggleRadioButton(radioButton2, accent, normalBorder, disabledBorder);

            // Configure the 1-second timer
            countdownTimer.Interval = 1000;
            countdownTimer.Tick += CountdownTimer_Tick;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            int minutes = GetSelectedMinutes();
            if (minutes <= 0) return;

            remainingTime = TimeSpan.FromMinutes(minutes);
            UpdateCountdownDisplay();

            // Lock inputs while running
            button2.Enabled = false;
            button3.Enabled = true;
            comboBox1.Enabled = false;
            radioButton1.Enabled = false;
            radioButton2.Enabled = false;

            countdownTimer.Start();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            countdownTimer.Stop();

            // Re-enable inputs
            button2.Enabled = true;
            button3.Enabled = false;
            comboBox1.Enabled = true;
            radioButton1.Enabled = true;
            radioButton2.Enabled = true;

            label2.Text = "Timer stopped";
            notifyIcon1.Text = "Sleep Timer (Idle)";
        }

        private void CountdownTimer_Tick(object sender, EventArgs e)
        {
            remainingTime = remainingTime.Subtract(TimeSpan.FromSeconds(1));

            if (remainingTime.TotalSeconds <= 0)
            {
                countdownTimer.Stop();
                ExecutePowerAction();
            }
            else
            {
                UpdateCountdownDisplay();
            }
        }

        private void ExecutePowerAction()
        {
            // Reset UI state before sleeping so it's ready when the PC wakes back up
            button3_Click(this, EventArgs.Empty);

            if (radioButton1.Checked)
            {
                // Puts the PC into Sleep (Hibernate = false, ForceCritical = false, DisableWakeEvent = false)
                Application.SetSuspendState(PowerState.Suspend, false, false);
            }
            else if (radioButton2.Checked)
            {
                // Shuts down Windows cleanly (/s = shutdown, /t 0 = immediately)
                Process.Start(new ProcessStartInfo("shutdown", "/s /t 0")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
        }

        private int GetSelectedMinutes()
        {
            return comboBox1.SelectedIndex switch
            {
                0 => 30,
                1 => 60,
                2 => 90,
                3 => 120,
                4 => 150,
                5 => 180,
                6 => 210,
                _ => 30
            };
        }

        private void UpdateCountdownDisplay()
        {
            string formatted = remainingTime.ToString(@"hh\:mm\:ss");
            label2.Text = formatted;
            // Update the tray icon hover tooltip so you can check time without opening the popup
            notifyIcon1.Text = $"Sleep Timer: {formatted} left";
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                this.ShowInTaskbar = false;
                notifyIcon1.Visible = true;
            }
        }

        private void StyleButtonByState(Button btn, Color enabledBorder, Color disabledBorder)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;

            // Apply initial color immediately
            btn.FlatAppearance.BorderColor = btn.Enabled ? enabledBorder : disabledBorder;

            // Automatically update whenever btn.Enabled changes
            btn.EnabledChanged += (s, e) =>
            {
                btn.FlatAppearance.BorderColor = btn.Enabled ? enabledBorder : disabledBorder;
            };
        }

        private void StyleToggleRadioButton(RadioButton rb, Color activeBorder, Color inactiveBorder, Color disabledBorder)
        {
            rb.Appearance = Appearance.Button;
            rb.FlatStyle = FlatStyle.Flat;
            rb.FlatAppearance.BorderSize = 2;
            rb.TextAlign = ContentAlignment.MiddleCenter;

            void UpdateStyle()
            {
                if (!rb.Enabled)
                {
                    rb.FlatAppearance.BorderColor = disabledBorder;
                    rb.BackColor = Color.FromArgb(38, 38, 38);
                }
                else if (rb.Checked)
                {
                    rb.FlatAppearance.BorderColor = activeBorder;
                    rb.BackColor = Color.FromArgb(45, 55, 70); // Subtle highlight when selected
                }
                else
                {
                    rb.FlatAppearance.BorderColor = inactiveBorder;
                    rb.BackColor = Color.FromArgb(45, 45, 45);
                }
            }

            UpdateStyle();
            rb.CheckedChanged += (s, e) => UpdateStyle();
            rb.EnabledChanged += (s, e) => UpdateStyle();
        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            ShowFromTray();
        }

        private void ShowFromTray()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
            notifyIcon1.Visible = false;
        }

        private void showToolStripMenuItem_Click(object sender, EventArgs e)
        {
            PositionBottomRight();
            allowVisible = true;
            this.Show();
            this.Activate();
        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            isExiting = true;
            notifyIcon1.Visible = false;
            Application.Exit();
        }

        private void notifyIcon1_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                TogglePopup();
            }
        }

        private void TogglePopup()
        {
            if (this.Visible)
            {
                this.Hide();
            }
            else
            {
                PositionBottomRight();
                allowVisible = true;
                this.Show();
                this.Activate();
            }
        }

        private void Form1_Deactivate(object sender, EventArgs e)
        {
            if (!isExiting)
                this.Hide();
        }

        private void PositionBottomRight()
        {
            // WorkingArea automatically accounts for the taskbar height/position
            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            int margin = 10; // Small gap from screen edges

            int x = workingArea.Right - this.Width - margin;
            int y = workingArea.Bottom - this.Height - margin;

            this.Location = new Point(x, y);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!isExiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();
            }
            base.OnFormClosing(e);
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!allowVisible)
            {
                value = false;
                if (!this.IsHandleCreated) CreateHandle();
            }
            base.SetVisibleCore(value);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Color.FromArgb(60, 60, 60), 1))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Hide();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {
            // Add your logic here for when radioButton1's checked state changes.
        }
    }
}
