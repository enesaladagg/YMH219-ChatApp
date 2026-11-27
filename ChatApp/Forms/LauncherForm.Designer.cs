using YMH219.ChatApp.Controls;

namespace YMH219.ChatApp.Forms;

partial class LauncherForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        titleLabel = new Label();
        subtitleLabel = new Label();
        demoButton = new ModernButton();
        serverButton = new ModernButton();
        clientButton = new ModernButton();
        footerLabel = new Label();
        SuspendLayout();
        //
        // titleLabel
        //
        titleLabel.Font = new Font("Segoe UI Semibold", 22F);
        titleLabel.Location = new Point(24, 28);
        titleLabel.Name = "titleLabel";
        titleLabel.Size = new Size(392, 48);
        titleLabel.Text = "💬 YMH219 Chat";
        titleLabel.TextAlign = ContentAlignment.MiddleCenter;
        //
        // subtitleLabel
        //
        subtitleLabel.Location = new Point(24, 80);
        subtitleLabel.Name = "subtitleLabel";
        subtitleLabel.Size = new Size(392, 24);
        subtitleLabel.Tag = "muted";
        subtitleLabel.Text = "TCP istemci-sunucu sohbet sistemi";
        subtitleLabel.TextAlign = ContentAlignment.MiddleCenter;
        //
        // demoButton
        //
        demoButton.Font = new Font("Segoe UI Semibold", 11F);
        demoButton.Location = new Point(60, 132);
        demoButton.Name = "demoButton";
        demoButton.Size = new Size(320, 52);
        demoButton.TabIndex = 0;
        demoButton.Text = "Hızlı Test: 1 Sunucu + 2 İstemci";
        demoButton.Icon = "\uE945";
        demoButton.Click += DemoButton_Click;
        //
        // serverButton
        //
        serverButton.Location = new Point(60, 196);
        serverButton.Name = "serverButton";
        serverButton.Size = new Size(154, 46);
        serverButton.TabIndex = 1;
        serverButton.Text = "Sunucu Aç";
        serverButton.Icon = "\uE977";
        serverButton.Variant = ButtonVariant.Secondary;
        serverButton.Click += ServerButton_Click;
        //
        // clientButton
        //
        clientButton.Location = new Point(226, 196);
        clientButton.Name = "clientButton";
        clientButton.Size = new Size(154, 46);
        clientButton.TabIndex = 2;
        clientButton.Text = "İstemci Aç";
        clientButton.Icon = "\uE77B";
        clientButton.Variant = ButtonVariant.Secondary;
        clientButton.Click += ClientButton_Click;
        //
        // footerLabel
        //
        footerLabel.Font = new Font("Segoe UI", 8.5F);
        footerLabel.Location = new Point(24, 274);
        footerLabel.Name = "footerLabel";
        footerLabel.Size = new Size(392, 22);
        footerLabel.Tag = "muted";
        footerLabel.Text = "Enes ALADAĞ · 250541128 · Nesne Tabanlı Programlama";
        footerLabel.TextAlign = ContentAlignment.MiddleCenter;
        //
        // LauncherForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(440, 312);
        Controls.Add(titleLabel);
        Controls.Add(subtitleLabel);
        Controls.Add(demoButton);
        Controls.Add(serverButton);
        Controls.Add(clientButton);
        Controls.Add(footerLabel);
        Font = new Font("Segoe UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Name = "LauncherForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 Chat — Başlangıç";
        ResumeLayout(false);
    }

    #endregion

    private Label titleLabel;
    private Label subtitleLabel;
    private ModernButton demoButton;
    private ModernButton serverButton;
    private ModernButton clientButton;
    private Label footerLabel;
}
