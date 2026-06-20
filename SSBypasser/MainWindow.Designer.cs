
namespace SSBypasser
{
    partial class MainWindow
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.windowListCheckBox = new System.Windows.Forms.CheckedListBox();
            this.taskbarPanel = new System.Windows.Forms.Panel();
            this.taskbarStatusLabel = new System.Windows.Forms.Label();
            this.hideTaskbarCheckBox = new System.Windows.Forms.CheckBox();
            this.taskbarPanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // taskbarPanel
            // 
            this.taskbarPanel.Controls.Add(this.taskbarStatusLabel);
            this.taskbarPanel.Controls.Add(this.hideTaskbarCheckBox);
            this.taskbarPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.taskbarPanel.Location = new System.Drawing.Point(0, 0);
            this.taskbarPanel.Name = "taskbarPanel";
            this.taskbarPanel.Padding = new System.Windows.Forms.Padding(8, 8, 8, 4);
            this.taskbarPanel.Size = new System.Drawing.Size(328, 56);
            this.taskbarPanel.TabIndex = 1;
            // 
            // hideTaskbarCheckBox
            // 
            this.hideTaskbarCheckBox.AutoSize = true;
            this.hideTaskbarCheckBox.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.5F, System.Drawing.FontStyle.Bold);
            this.hideTaskbarCheckBox.Location = new System.Drawing.Point(11, 8);
            this.hideTaskbarCheckBox.Name = "hideTaskbarCheckBox";
            this.hideTaskbarCheckBox.Size = new System.Drawing.Size(242, 19);
            this.hideTaskbarCheckBox.TabIndex = 0;
            this.hideTaskbarCheckBox.Text = "Hide Taskbar From Shared Screen";
            this.hideTaskbarCheckBox.UseVisualStyleBackColor = true;
            // 
            // taskbarStatusLabel
            // 
            this.taskbarStatusLabel.AutoSize = true;
            this.taskbarStatusLabel.ForeColor = System.Drawing.SystemColors.GrayText;
            this.taskbarStatusLabel.Location = new System.Drawing.Point(27, 32);
            this.taskbarStatusLabel.Name = "taskbarStatusLabel";
            this.taskbarStatusLabel.Size = new System.Drawing.Size(150, 13);
            this.taskbarStatusLabel.TabIndex = 1;
            this.taskbarStatusLabel.Text = "Taskbar: detecting...";
            // 
            // windowListCheckBox
            // 
            this.windowListCheckBox.CheckOnClick = true;
            this.windowListCheckBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this.windowListCheckBox.FormattingEnabled = true;
            this.windowListCheckBox.Location = new System.Drawing.Point(0, 56);
            this.windowListCheckBox.Name = "windowListCheckBox";
            this.windowListCheckBox.Size = new System.Drawing.Size(328, 368);
            this.windowListCheckBox.TabIndex = 0;
            // 
            // MainWindow
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(328, 424);
            this.Controls.Add(this.windowListCheckBox);
            this.Controls.Add(this.taskbarPanel);
            this.Name = "MainWindow";
            this.Text = "SS Bypasser";
            this.taskbarPanel.ResumeLayout(false);
            this.taskbarPanel.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.CheckedListBox windowListCheckBox;
        private System.Windows.Forms.Panel taskbarPanel;
        private System.Windows.Forms.CheckBox hideTaskbarCheckBox;
        private System.Windows.Forms.Label taskbarStatusLabel;
    }
}

