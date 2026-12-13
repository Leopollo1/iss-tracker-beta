namespace SatelliteOrbitDashboard;

partial class Form1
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
        Text = "OrbitScope";
        Name = "OrbitScope";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1100, 700);
        Size = new Size(1280, 820);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(8, 18, 31);
        ForeColor = Color.FromArgb(231, 238, 246);
        Font = new Font("Segoe UI", 9F);
    }

    #endregion
}
