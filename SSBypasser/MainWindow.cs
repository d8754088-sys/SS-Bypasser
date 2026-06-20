using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace SSBypasser
{
    public partial class MainWindow : Form
    {
        public class WindowInfo
        {
            public String Title { get; set; }
            public IntPtr Handle { get; set; }
            public Boolean stillExists = false;
            public override string ToString()
            {
                return Title;
            }
        }
        public MainWindow()
        {
            InitializeComponent();

            // Wire up taskbar checkbox click
            hideTaskbarCheckBox.CheckedChanged += HideTaskbarCheckBox_CheckedChanged;

            // Restore taskbar visibility on exit
            this.FormClosing += MainWindow_FormClosing;

            var timer = new Timer();
            timer.Interval = 500;
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        Boolean flagToPreserveSettings = false;
        Boolean taskbarFlagToPreserveSettings = false;

        private void HideTaskbarCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (!taskbarFlagToPreserveSettings) return;
            TaskbarHandler.SetTaskbarCaptureHidden(hideTaskbarCheckBox.Checked);
        }

        private void MainWindow_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Restore taskbar to visible in captures when the app closes
            try
            {
                if (TaskbarHandler.IsTaskbarCaptureHidden())
                {
                    TaskbarHandler.SetTaskbarCaptureHidden(false);
                }
            }
            catch { }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            // === Taskbar handling ===
            UpdateTaskbarStatus();

            // Continuously enforce hiding on shell overlays (Start Menu, Search, etc.)
            // since these windows are created/destroyed dynamically
            if (hideTaskbarCheckBox.Checked)
            {
                TaskbarHandler.EnforceShellOverlayHiding();
            }

            // === Existing window list handling ===
            foreach (WindowInfo window in windowListCheckBox.Items) window.stillExists = false;
            var currWindows = WindowHandler.GetVisibleWindows();
            foreach (var window in currWindows)
            {
                var existingWindow = windowListCheckBox.Items.Cast<WindowInfo>().FirstOrDefault(i => i.Handle == window.Key);
                if (existingWindow != null)
                {
                    existingWindow.stillExists = true;
                    existingWindow.Title = window.Value;
                }
                else windowListCheckBox.Items.Add(new WindowInfo { Title = window.Value, Handle = window.Key, stillExists = true });
            }
            foreach (var window in windowListCheckBox.Items.Cast<WindowInfo>().ToArray()) if (window.stillExists == false) windowListCheckBox.Items.Remove(window);
            foreach (var window in windowListCheckBox.Items.Cast<WindowInfo>().ToArray())
            {
                var status = WindowHandler.GetWindowDisplayAffinity(window.Handle) > 0;
                var target = windowListCheckBox.GetItemChecked(windowListCheckBox.Items.IndexOf(window));
                if (target != status && flagToPreserveSettings)
                {
                    WindowHandler.SetWindowDisplayAffinity(window.Handle, target ? 0x11 : 0x0);
                    status = WindowHandler.GetWindowDisplayAffinity(window.Handle) > 0;
                }
                windowListCheckBox.SetItemChecked(windowListCheckBox.Items.IndexOf(window), status);
            }
            flagToPreserveSettings = true;
        }

        private void UpdateTaskbarStatus()
        {
            var isAutoHide = TaskbarHandler.IsTaskbarAutoHide();
            var position = TaskbarHandler.GetTaskbarPosition();
            var posText = position.ToString();
            var taskbarCount = TaskbarHandler.FindAllTaskbars().Count;

            if (isAutoHide)
            {
                // Auto-hide is on — skip hiding, disable checkbox
                hideTaskbarCheckBox.Enabled = false;
                taskbarStatusLabel.Text = "Taskbar: " + posText + " • Auto-hide enabled — skipped";

                // If it was previously hidden, restore it
                if (TaskbarHandler.IsTaskbarCaptureHidden())
                {
                    TaskbarHandler.SetTaskbarCaptureHidden(false);
                }
                taskbarFlagToPreserveSettings = false;
                hideTaskbarCheckBox.Checked = false;
                taskbarFlagToPreserveSettings = true;
                return;
            }

            hideTaskbarCheckBox.Enabled = true;

            // Sync checkbox with actual state
            var isHidden = TaskbarHandler.IsTaskbarCaptureHidden();
            var userChecked = hideTaskbarCheckBox.Checked;

            if (userChecked != isHidden && taskbarFlagToPreserveSettings)
            {
                // User changed the checkbox — apply the change
                TaskbarHandler.SetTaskbarCaptureHidden(userChecked);
                isHidden = TaskbarHandler.IsTaskbarCaptureHidden();
            }

            // Update checkbox to reflect actual state (without triggering the event)
            taskbarFlagToPreserveSettings = false;
            hideTaskbarCheckBox.Checked = isHidden;
            taskbarFlagToPreserveSettings = true;

            // Update status label
            var monitorInfo = taskbarCount > 1 ? " • " + taskbarCount + " monitors" : "";
            if (isHidden)
            {
                taskbarStatusLabel.Text = "Taskbar: " + posText + " • Hidden from captures" + monitorInfo;
                taskbarStatusLabel.ForeColor = System.Drawing.Color.Green;
            }
            else
            {
                taskbarStatusLabel.Text = "Taskbar: " + posText + " • Visible in captures" + monitorInfo;
                taskbarStatusLabel.ForeColor = System.Drawing.SystemColors.GrayText;
            }
        }
    }
}

