using System.ComponentModel;
using YMH219.ChatApp.Models;
using YMH219.ChatApp.Rendering;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Controls;

/// <summary>Sohbet listesi: avatar, son mesaj, saat, okunmamış rozeti ve çevrimiçi noktası.</summary>
public class ConversationList : ListBox
{
    private readonly Font _titleFont = new("Segoe UI Semibold", 10.5F);
    private readonly Font _previewFont = new("Segoe UI", 9F);
    private readonly Font _smallFont = new("Segoe UI", 8F);
    private readonly Font _avatarFont = new("Segoe UI Semibold", 12F);
    private bool _refreshing;

    public ConversationList()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        DoubleBuffered = true;
        Theme.UseDarkScrollBars(this);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ChatStore? Store { get; set; }

    /// <summary>Kullanıcı bir sohbet seçtiğinde (yenileme sırasında tetiklenmez).</summary>
    public event Action<Conversation>? Picked;

    public void SetItems(IReadOnlyList<Conversation> items, Conversation? current)
    {
        _refreshing = true;
        int top = TopIndex;
        BeginUpdate();
        if (!Items.Cast<Conversation>().SequenceEqual(items))
        {
            Items.Clear();
            Items.AddRange(items.Cast<object>().ToArray());
            if (top < Items.Count)
                TopIndex = top;
        }

        int index = current is null ? -1 : Items.IndexOf(current);
        if (SelectedIndex != index)
            SelectedIndex = index;
        EndUpdate();
        _refreshing = false;
        Invalidate();
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        if (!_refreshing && SelectedItem is Conversation conversation)
            Picked?.Invoke(conversation);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ItemHeight = LogicalToDeviceUnits(64);
    }

    private int S(int value) => LogicalToDeviceUnits(value);

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count || Store is null)
            return;

        var conversation = (Conversation)Items[e.Index]!;
        bool selected = (e.State & DrawItemState.Selected) != 0;
        Graphics g = e.Graphics;
        using (var back = new SolidBrush(selected ? Theme.Hover : Theme.Surface))
            g.FillRectangle(back, e.Bounds);

        var avatar = new Rectangle(e.Bounds.X + S(12), e.Bounds.Y + S(10), S(44), S(44));
        string? symbol = conversation.Type switch
        {
            ConversationType.General => "#",
            ConversationType.Group => "👥",
            _ => null
        };
        Theme.DrawAvatar(g, avatar, conversation.Title, _avatarFont, symbol);

        if (conversation.Type == ConversationType.Direct && Store.User(conversation.Target)?.Online == true)
        {
            var dot = new Rectangle(avatar.Right - S(13), avatar.Bottom - S(13), S(13), S(13));
            using var online = new SolidBrush(Theme.Success);
            using var ring = new Pen(selected ? Theme.Hover : Theme.Surface, S(2));
            g.FillEllipse(online, dot);
            g.DrawEllipse(ring, dot);
        }

        ChatMessage? last = conversation.Last;
        int left = avatar.Right + S(10), right = e.Bounds.Right - S(10);
        string time = last is null ? "" : last.Time.Date == DateTime.Today ? last.Time.ToString("HH:mm") : last.Time.ToString("dd.MM");
        EmojiText.Draw(g, conversation.Title, _titleFont, DeviceDpi,
            new Rectangle(left, e.Bounds.Y + S(11), right - left - S(46), S(21)), Theme.Text, singleLine: true);
        TextRenderer.DrawText(g, time, _smallFont, new Rectangle(right - S(50), e.Bounds.Y + S(13), S(50), S(18)),
            conversation.Unread > 0 ? Theme.Accent : Theme.Muted, TextFormatFlags.Right);

        string preview;
        if (conversation is { Type: ConversationType.Group, Active: false })
            preview = "Bu grubun üyesi değilsiniz";
        else if (last is null)
            preview = conversation.Type == ConversationType.Direct ? Store.User(conversation.Target)?.About ?? "" : "Henüz mesaj yok";
        else
            preview = last.IsSystem || conversation.Type == ConversationType.Direct && !last.IsOwn ? last.Preview
                : $"{(last.IsOwn ? "Sen" : last.Sender)}: {last.Preview}";

        int badge = conversation.Unread > 0 ? S(30) : 0;
        EmojiText.Draw(g, preview.ReplaceLineEndings(" "), _previewFont, DeviceDpi,
            new Rectangle(left, e.Bounds.Y + S(34), right - left - badge, S(20)), Theme.Muted, singleLine: true);

        if (conversation.Unread > 0)
        {
            var circle = new Rectangle(right - S(24), e.Bounds.Y + S(34), S(24), S(20));
            Theme.FillRounded(g, circle, S(10), Theme.Accent);
            TextRenderer.DrawText(g, conversation.Unread > 99 ? "99+" : conversation.Unread.ToString(), _smallFont, circle,
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _titleFont.Dispose();
            _previewFont.Dispose();
            _smallFont.Dispose();
            _avatarFont.Dispose();
        }

        base.Dispose(disposing);
    }
}
