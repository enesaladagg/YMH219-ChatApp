using YMH219.ChatApp.Controls;

namespace YMH219.ChatApp.Forms;

partial class ServerForm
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
        components = new System.ComponentModel.Container();
        topPanel = new Panel();
        portLabel = new Label();
        portPanel = new RoundedPanel();
        portBox = new TextBox();
        lanCheck = new CheckBox();
        startButton = new ModernButton();
        stopButton = new ModernButton();
        statusDot = new Label();
        statusLabel = new Label();
        statsTable = new TableLayoutPanel();
        clientCard = new Panel();
        clientCountValue = new Label();
        clientCountCaption = new Label();
        messageCard = new Panel();
        messageCountValue = new Label();
        messageCountCaption = new Label();
        uptimeCard = new Panel();
        uptimeValue = new Label();
        uptimeCaption = new Label();
        clientGrid = new DataGridView();
        userColumn = new DataGridViewTextBoxColumn();
        addressColumn = new DataGridViewTextBoxColumn();
        connectedColumn = new DataGridViewTextBoxColumn();
        countColumn = new DataGridViewTextBoxColumn();
        logPanel = new Panel();
        logBox = new RichTextBox();
        logLabel = new Label();
        bottomPanel = new Panel();
        announcePanel = new RoundedPanel();
        announceBox = new TextBox();
        announceButton = new ModernButton();
        kickButton = new ModernButton();
        exportButton = new ModernButton();
        uptimeTimer = new System.Windows.Forms.Timer(components);
        topPanel.SuspendLayout();
        portPanel.SuspendLayout();
        statsTable.SuspendLayout();
        clientCard.SuspendLayout();
        messageCard.SuspendLayout();
        uptimeCard.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)clientGrid).BeginInit();
        logPanel.SuspendLayout();
        bottomPanel.SuspendLayout();
        announcePanel.SuspendLayout();
        SuspendLayout();
        //
        // topPanel
        //
        topPanel.Controls.Add(portLabel);
        topPanel.Controls.Add(portPanel);
        topPanel.Controls.Add(lanCheck);
        topPanel.Controls.Add(startButton);
        topPanel.Controls.Add(stopButton);
        topPanel.Controls.Add(statusDot);
        topPanel.Controls.Add(statusLabel);
        topPanel.Dock = DockStyle.Top;
        topPanel.Name = "topPanel";
        topPanel.Size = new Size(760, 92);
        topPanel.TabIndex = 0;
        topPanel.Tag = "surface";
        //
        // portLabel
        //
        portLabel.Font = new Font("Segoe UI", 8F);
        portLabel.Location = new Point(14, 6);
        portLabel.Name = "portLabel";
        portLabel.Size = new Size(70, 18);
        portLabel.Tag = "muted";
        portLabel.Text = "PORT";
        //
        // portPanel
        //
        portPanel.Controls.Add(portBox);
        portPanel.Location = new Point(14, 26);
        portPanel.Name = "portPanel";
        portPanel.Padding = new Padding(10, 7, 10, 0);
        portPanel.Size = new Size(84, 34);
        portPanel.TabIndex = 0;
        //
        // portBox
        //
        portBox.BorderStyle = BorderStyle.None;
        portBox.Dock = DockStyle.Fill;
        portBox.MaxLength = 5;
        portBox.Name = "portBox";
        portBox.TabIndex = 0;
        //
        // lanCheck
        //
        lanCheck.AutoSize = true;
        lanCheck.Checked = true;
        lanCheck.CheckState = CheckState.Checked;
        lanCheck.Location = new Point(112, 33);
        lanCheck.Name = "lanCheck";
        lanCheck.TabIndex = 1;
        lanCheck.Text = "Yerel ağa aç";
        //
        // startButton
        //
        startButton.Location = new Point(236, 26);
        startButton.Name = "startButton";
        startButton.Size = new Size(110, 34);
        startButton.TabIndex = 2;
        startButton.Text = "Başlat";
        startButton.Icon = "\uE768";
        startButton.Click += StartButton_Click;
        //
        // stopButton
        //
        stopButton.Location = new Point(354, 26);
        stopButton.Name = "stopButton";
        stopButton.Size = new Size(110, 34);
        stopButton.TabIndex = 3;
        stopButton.Text = "Durdur";
        stopButton.Icon = "\uE71A";
        stopButton.Variant = ButtonVariant.Secondary;
        stopButton.Click += StopButton_Click;
        //
        // statusDot
        //
        statusDot.AutoSize = true;
        statusDot.Font = new Font("Segoe UI", 8F);
        statusDot.Location = new Point(14, 68);
        statusDot.Name = "statusDot";
        statusDot.Text = "●";
        //
        // statusLabel
        //
        statusLabel.AutoSize = true;
        statusLabel.Font = new Font("Segoe UI", 8.5F);
        statusLabel.Location = new Point(30, 67);
        statusLabel.Name = "statusLabel";
        statusLabel.Tag = "muted";
        statusLabel.Text = "Sunucu kapalı";
        //
        // statsTable
        //
        statsTable.ColumnCount = 3;
        statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        statsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
        statsTable.Controls.Add(clientCard, 0, 0);
        statsTable.Controls.Add(messageCard, 1, 0);
        statsTable.Controls.Add(uptimeCard, 2, 0);
        statsTable.Dock = DockStyle.Top;
        statsTable.Name = "statsTable";
        statsTable.Padding = new Padding(8, 8, 8, 4);
        statsTable.RowCount = 1;
        statsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        statsTable.Size = new Size(760, 92);
        statsTable.TabIndex = 4;
        //
        // clientCard
        //
        clientCard.Controls.Add(clientCountValue);
        clientCard.Controls.Add(clientCountCaption);
        clientCard.Dock = DockStyle.Fill;
        clientCard.Margin = new Padding(6, 3, 6, 3);
        clientCard.Name = "clientCard";
        clientCard.Padding = new Padding(12, 6, 12, 6);
        clientCard.Tag = "card";
        //
        // clientCountValue
        //
        clientCountValue.Dock = DockStyle.Fill;
        clientCountValue.Font = new Font("Segoe UI Semibold", 18F);
        clientCountValue.Name = "clientCountValue";
        clientCountValue.Text = "0";
        //
        // clientCountCaption
        //
        clientCountCaption.Dock = DockStyle.Top;
        clientCountCaption.Font = new Font("Segoe UI", 8.5F);
        clientCountCaption.Name = "clientCountCaption";
        clientCountCaption.Size = new Size(200, 20);
        clientCountCaption.Tag = "muted";
        clientCountCaption.Text = "Bağlı istemci";
        //
        // messageCard
        //
        messageCard.Controls.Add(messageCountValue);
        messageCard.Controls.Add(messageCountCaption);
        messageCard.Dock = DockStyle.Fill;
        messageCard.Margin = new Padding(6, 3, 6, 3);
        messageCard.Name = "messageCard";
        messageCard.Padding = new Padding(12, 6, 12, 6);
        messageCard.Tag = "card";
        //
        // messageCountValue
        //
        messageCountValue.Dock = DockStyle.Fill;
        messageCountValue.Font = new Font("Segoe UI Semibold", 18F);
        messageCountValue.Name = "messageCountValue";
        messageCountValue.Text = "0";
        //
        // messageCountCaption
        //
        messageCountCaption.Dock = DockStyle.Top;
        messageCountCaption.Font = new Font("Segoe UI", 8.5F);
        messageCountCaption.Name = "messageCountCaption";
        messageCountCaption.Size = new Size(200, 20);
        messageCountCaption.Tag = "muted";
        messageCountCaption.Text = "Toplam mesaj";
        //
        // uptimeCard
        //
        uptimeCard.Controls.Add(uptimeValue);
        uptimeCard.Controls.Add(uptimeCaption);
        uptimeCard.Dock = DockStyle.Fill;
        uptimeCard.Margin = new Padding(6, 3, 6, 3);
        uptimeCard.Name = "uptimeCard";
        uptimeCard.Padding = new Padding(12, 6, 12, 6);
        uptimeCard.Tag = "card";
        //
        // uptimeValue
        //
        uptimeValue.Dock = DockStyle.Fill;
        uptimeValue.Font = new Font("Segoe UI Semibold", 18F);
        uptimeValue.Name = "uptimeValue";
        uptimeValue.Text = "—";
        //
        // uptimeCaption
        //
        uptimeCaption.Dock = DockStyle.Top;
        uptimeCaption.Font = new Font("Segoe UI", 8.5F);
        uptimeCaption.Name = "uptimeCaption";
        uptimeCaption.Size = new Size(200, 20);
        uptimeCaption.Tag = "muted";
        uptimeCaption.Text = "Çalışma süresi";
        //
        // clientGrid
        //
        clientGrid.AllowUserToAddRows = false;
        clientGrid.AllowUserToDeleteRows = false;
        clientGrid.AllowUserToResizeRows = false;
        clientGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        clientGrid.BorderStyle = BorderStyle.None;
        clientGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        clientGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        clientGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        clientGrid.Columns.AddRange(new DataGridViewColumn[] { userColumn, addressColumn, connectedColumn, countColumn });
        clientGrid.Dock = DockStyle.Fill;
        clientGrid.MultiSelect = false;
        clientGrid.Name = "clientGrid";
        clientGrid.ReadOnly = true;
        clientGrid.RowHeadersVisible = false;
        clientGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        clientGrid.TabIndex = 5;
        clientGrid.SelectionChanged += ClientGrid_SelectionChanged;
        //
        // userColumn
        //
        userColumn.HeaderText = "Kullanıcı";
        userColumn.Name = "userColumn";
        userColumn.ReadOnly = true;
        //
        // addressColumn
        //
        addressColumn.FillWeight = 130F;
        addressColumn.HeaderText = "IP adresi : port";
        addressColumn.Name = "addressColumn";
        addressColumn.ReadOnly = true;
        //
        // connectedColumn
        //
        connectedColumn.FillWeight = 90F;
        connectedColumn.HeaderText = "Bağlantı zamanı";
        connectedColumn.Name = "connectedColumn";
        connectedColumn.ReadOnly = true;
        //
        // countColumn
        //
        countColumn.FillWeight = 60F;
        countColumn.HeaderText = "Mesaj";
        countColumn.Name = "countColumn";
        countColumn.ReadOnly = true;
        //
        // logPanel
        //
        logPanel.Controls.Add(logBox);
        logPanel.Controls.Add(logLabel);
        logPanel.Dock = DockStyle.Bottom;
        logPanel.Name = "logPanel";
        logPanel.Padding = new Padding(14, 0, 14, 0);
        logPanel.Size = new Size(760, 200);
        logPanel.TabIndex = 6;
        //
        // logBox
        //
        logBox.BorderStyle = BorderStyle.None;
        logBox.DetectUrls = false;
        logBox.Dock = DockStyle.Fill;
        logBox.Font = new Font("Cascadia Mono", 8.5F);
        logBox.Name = "logBox";
        logBox.ReadOnly = true;
        logBox.TabIndex = 0;
        logBox.Text = "";
        //
        // logLabel
        //
        logLabel.Dock = DockStyle.Top;
        logLabel.Font = new Font("Segoe UI Semibold", 8.5F);
        logLabel.Name = "logLabel";
        logLabel.Size = new Size(732, 30);
        logLabel.Tag = "muted";
        logLabel.Text = "OLAY GÜNLÜĞÜ";
        logLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // bottomPanel
        //
        bottomPanel.Controls.Add(announcePanel);
        bottomPanel.Controls.Add(announceButton);
        bottomPanel.Controls.Add(kickButton);
        bottomPanel.Controls.Add(exportButton);
        bottomPanel.Dock = DockStyle.Bottom;
        bottomPanel.Name = "bottomPanel";
        bottomPanel.Size = new Size(760, 104);
        bottomPanel.TabIndex = 7;
        bottomPanel.Tag = "surface";
        //
        // announcePanel
        //
        announcePanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        announcePanel.Controls.Add(announceBox);
        announcePanel.Location = new Point(14, 12);
        announcePanel.Name = "announcePanel";
        announcePanel.Padding = new Padding(12, 8, 12, 0);
        announcePanel.Size = new Size(580, 36);
        announcePanel.TabIndex = 0;
        //
        // announceBox
        //
        announceBox.BorderStyle = BorderStyle.None;
        announceBox.Dock = DockStyle.Fill;
        announceBox.Name = "announceBox";
        announceBox.PlaceholderText = "Tüm istemcilere sistem duyurusu…";
        announceBox.TabIndex = 0;
        announceBox.KeyDown += AnnounceBox_KeyDown;
        //
        // announceButton
        //
        announceButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        announceButton.Location = new Point(606, 12);
        announceButton.Name = "announceButton";
        announceButton.Size = new Size(140, 36);
        announceButton.TabIndex = 1;
        announceButton.Text = "Duyuru Gönder";
        announceButton.Icon = "\uE789";
        announceButton.Click += AnnounceButton_Click;
        //
        // kickButton
        //
        kickButton.Location = new Point(14, 56);
        kickButton.Name = "kickButton";
        kickButton.Size = new Size(210, 36);
        kickButton.TabIndex = 2;
        kickButton.Text = "Bağlantıyı Kes (Kick)";
        kickButton.Icon = "\uE8F8";
        kickButton.Variant = ButtonVariant.Danger;
        kickButton.Click += KickButton_Click;
        //
        // exportButton
        //
        exportButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        exportButton.Location = new Point(566, 56);
        exportButton.Name = "exportButton";
        exportButton.Size = new Size(180, 36);
        exportButton.TabIndex = 3;
        exportButton.Text = "Günlüğü Dışa Aktar";
        exportButton.Icon = "\uE896";
        exportButton.Variant = ButtonVariant.Secondary;
        exportButton.Click += ExportButton_Click;
        //
        // uptimeTimer
        //
        uptimeTimer.Enabled = true;
        uptimeTimer.Interval = 1000;
        uptimeTimer.Tick += UptimeTimer_Tick;
        //
        // ServerForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(760, 640);
        Controls.Add(clientGrid);
        Controls.Add(statsTable);
        Controls.Add(topPanel);
        Controls.Add(logPanel);
        Controls.Add(bottomPanel);
        Font = new Font("Segoe UI", 9.75F);
        MinimumSize = new Size(680, 560);
        Name = "ServerForm";
        Text = "YMH219 Chat — Sunucu";
        topPanel.ResumeLayout(false);
        topPanel.PerformLayout();
        portPanel.ResumeLayout(false);
        portPanel.PerformLayout();
        statsTable.ResumeLayout(false);
        clientCard.ResumeLayout(false);
        messageCard.ResumeLayout(false);
        uptimeCard.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)clientGrid).EndInit();
        logPanel.ResumeLayout(false);
        bottomPanel.ResumeLayout(false);
        announcePanel.ResumeLayout(false);
        announcePanel.PerformLayout();
        ResumeLayout(false);
    }

    #endregion

    private Panel topPanel;
    private Label portLabel;
    private RoundedPanel portPanel;
    private TextBox portBox;
    private CheckBox lanCheck;
    private ModernButton startButton;
    private ModernButton stopButton;
    private Label statusDot;
    private Label statusLabel;
    private TableLayoutPanel statsTable;
    private Panel clientCard;
    private Label clientCountValue;
    private Label clientCountCaption;
    private Panel messageCard;
    private Label messageCountValue;
    private Label messageCountCaption;
    private Panel uptimeCard;
    private Label uptimeValue;
    private Label uptimeCaption;
    private DataGridView clientGrid;
    private DataGridViewTextBoxColumn userColumn;
    private DataGridViewTextBoxColumn addressColumn;
    private DataGridViewTextBoxColumn connectedColumn;
    private DataGridViewTextBoxColumn countColumn;
    private Panel logPanel;
    private RichTextBox logBox;
    private Label logLabel;
    private Panel bottomPanel;
    private RoundedPanel announcePanel;
    private TextBox announceBox;
    private ModernButton announceButton;
    private ModernButton kickButton;
    private ModernButton exportButton;
    private System.Windows.Forms.Timer uptimeTimer;
}
