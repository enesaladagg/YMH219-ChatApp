using System.Net;
using System.Net.Sockets;
using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Network;
using YMH219.ChatApp.Protocol;
using YMH219.ChatApp.Services;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

/// <summary>Sunucu yönetim paneli: istemci listesi, olay günlüğü, duyuru ve kick.</summary>
public partial class ServerForm : Form
{
    private const int MaxLogLines = 2000;

    private readonly ChatServer _server = new();
    private readonly List<ChatLogEntry> _history = [];
    private DateTime _startedAt;
    private bool _stopping;

    public ServerForm()
    {
        InitializeComponent();
        Theme.Apply(this);
        StyleGrid();
        Theme.Changed += StyleGrid;
        Disposed += (_, _) => Theme.Changed -= StyleGrid;
        Theme.UseDarkScrollBars(logBox);

        portBox.Text = ProtocolRules.DefaultPort.ToString();
        announceBox.MaxLength = ProtocolRules.MaxMessageLength;

        // Sunucu olayları arka plan iş parçacıklarından gelir.
        _server.Logged += entry => this.OnUi(() => AddLog(entry));
        _server.ClientsChanged += () => this.OnUi(RefreshClients);

        UpdateState();
    }

    public int Port => _server.Port;

    /// <summary>Sunucuyu başlatır; hata olursa günlüğe yazar ve false döner.</summary>
    public bool StartServer(int port, IPAddress bindAddress)
    {
        if (_server.IsRunning || _stopping)
            return false;

        lanCheck.Checked = !bindAddress.Equals(IPAddress.Loopback);
        try
        {
            _server.Start(port, bindAddress);
        }
        catch (SocketException ex)
        {
            string reason = ex.SocketErrorCode == SocketError.AddressAlreadyInUse
                ? $"{port} portu başka bir uygulama tarafından kullanılıyor."
                : ex.Message;
            AddLog(new ChatLogEntry(DateTime.Now, LogKind.Error, ProtocolRules.ServerName, string.Empty,
                $"Sunucu başlatılamadı: {reason}"));
            return false;
        }

        portBox.Text = _server.Port.ToString();
        _startedAt = DateTime.Now;
        UpdateState();
        return true;
    }

    private void StartButton_Click(object? sender, EventArgs e)
    {
        if (!int.TryParse(portBox.Text, out int port) || port is < 1 or > 65535)
        {
            MessageBox.Show(this, "Port 1-65535 arasında bir sayı olmalı.", "Sunucu",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        StartServer(port, lanCheck.Checked ? IPAddress.Any : IPAddress.Loopback);
    }

    private async void StopButton_Click(object? sender, EventArgs e) => await StopServerAsync();

    private async Task StopServerAsync()
    {
        if (_stopping)
            return;

        _stopping = true;
        UpdateState();
        try
        {
            await _server.StopAsync();
        }
        finally
        {
            _stopping = false;
            if (!IsDisposed)
                UpdateState();
        }
    }

    private void UpdateState()
    {
        bool running = _server.IsRunning;
        startButton.Enabled = !running && !_stopping;
        stopButton.Enabled = running && !_stopping;
        portBox.Enabled = !running && !_stopping;
        lanCheck.AutoCheck = !running && !_stopping; // Enabled=false koyu temada yazıyı okunmaz yapıyor.
        announceBox.Enabled = announceButton.Enabled = running;
        statusDot.ForeColor = running ? Theme.Success : Theme.Danger;

        if (!running)
        {
            statusLabel.Text = "Sunucu kapalı";
        }
        else if (lanCheck.Checked)
        {
            string addresses = string.Join(", ", NetworkInfo.LocalIPv4Addresses());
            statusLabel.Text = $"Çalışıyor · yerel ağ adresi: {(addresses.Length > 0 ? addresses : "bulunamadı")}  port {_server.Port}";
        }
        else
        {
            statusLabel.Text = $"Çalışıyor · yalnızca bu bilgisayar (127.0.0.1:{_server.Port})";
        }

        RefreshClients();
    }

    private void RefreshClients()
    {
        string? selected = SelectedUser();
        IReadOnlyList<ClientInfo> clients = _server.GetClients();

        // Satırlar yerinde güncellenir; seçim ve kaydırma konumu korunur.
        for (int i = clientGrid.Rows.Count - 1; i >= 0; i--)
        {
            if (!clients.Any(c => c.Username == (string)clientGrid.Rows[i].Cells[0].Value!))
                clientGrid.Rows.RemoveAt(i);
        }

        foreach (ClientInfo client in clients)
        {
            DataGridViewRow? row = clientGrid.Rows.Cast<DataGridViewRow>()
                .FirstOrDefault(r => (string)r.Cells[0].Value! == client.Username);
            if (row is null)
                row = clientGrid.Rows[clientGrid.Rows.Add(client.Username, "", "", "")];

            row.Cells[1].Value = client.RemoteEndPoint;
            row.Cells[2].Value = client.ConnectedAt.ToString("HH:mm:ss");
            row.Cells[3].Value = client.MessageCount;
        }

        if (selected is null)
            clientGrid.ClearSelection();

        clientCountValue.Text = clients.Count.ToString();
        messageCountValue.Text = _server.TotalMessages.ToString();
        kickButton.Enabled = SelectedUser() is not null;
    }

    private string? SelectedUser() =>
        clientGrid.SelectedRows.Count > 0 ? clientGrid.SelectedRows[0].Cells[0].Value as string : null;

    private void ClientGrid_SelectionChanged(object? sender, EventArgs e) => kickButton.Enabled = SelectedUser() is not null;

    private async void KickButton_Click(object? sender, EventArgs e)
    {
        if (SelectedUser() is not { } user)
            return;

        DialogResult answer = MessageBox.Show(this, $"{user} adlı istemcinin bağlantısı kesilsin mi?",
            "Bağlantıyı kes", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes)
            await _server.KickAsync(user);
    }

    private void AnnounceButton_Click(object? sender, EventArgs e) => Announce();

    private void AnnounceBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            Announce();
        }
    }

    private void Announce()
    {
        if (!_server.IsRunning || announceBox.Text.Trim().Length == 0)
            return;

        _server.Announce(announceBox.Text);
        announceBox.Clear();
    }

    private void ExportButton_Click(object? sender, EventArgs e) => ExportDialog.Show(this, _history, "sunucu");

    private void UptimeTimer_Tick(object? sender, EventArgs e) =>
        uptimeValue.Text = _server.IsRunning ? (DateTime.Now - _startedAt).ToString(@"hh\:mm\:ss") : "—";

    private void AddLog(ChatLogEntry entry)
    {
        _history.Add(entry);

        if (logBox.Lines.Length > MaxLogLines)
            logBox.Clear(); // Dışa aktarım _history'den yapıldığı için kayıp olmaz.

        logBox.SelectionStart = logBox.TextLength;
        logBox.SelectionColor = entry.Kind switch
        {
            LogKind.Error => Theme.Danger,
            LogKind.Private => Theme.Accent,
            LogKind.Message => Theme.Text,
            _ => Theme.Muted
        };
        logBox.AppendText(HistoryExporter.ToText([entry]).ReplaceLineEndings("\n"));
        logBox.SelectionStart = logBox.TextLength;
        logBox.ScrollToCaret();
    }

    private void StyleGrid()
    {
        clientGrid.BackgroundColor = Theme.Surface;
        clientGrid.GridColor = Theme.Border;
        clientGrid.EnableHeadersVisualStyles = false;

        DataGridViewCellStyle cell = clientGrid.DefaultCellStyle;
        cell.BackColor = Theme.Surface;
        cell.ForeColor = Theme.Text;
        cell.SelectionBackColor = Theme.OwnBubble;
        cell.SelectionForeColor = Color.White;

        DataGridViewCellStyle header = clientGrid.ColumnHeadersDefaultCellStyle;
        header.BackColor = Theme.Raised;
        header.ForeColor = Theme.Muted;
        header.SelectionBackColor = Theme.Raised;
        Theme.UseDarkScrollBars(clientGrid);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        clientGrid.RowTemplate.Height = LogicalToDeviceUnits(32);
        clientGrid.ColumnHeadersHeight = LogicalToDeviceUnits(34);
        foreach (DataGridViewRow row in clientGrid.Rows)
            row.Height = clientGrid.RowTemplate.Height;
        clientGrid.ClearSelection();
    }

    // Pencere kapanırken istemcilere "sunucu kapatıldı" bilgisi gitsin diye kapanış ertelenir.
    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.CloseReason != CloseReason.UserClosing || (!_server.IsRunning && !_stopping))
            return;

        e.Cancel = true;
        if (_stopping)
            return;

        await StopServerAsync();
        Close();
    }
}
