using YMH219.ChatApp.Controls;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Forms;

/// <summary>Küçük temalı diyaloglar: metin sorma ve listeden seçme (grup kurma, üye ekleme, iletme).</summary>
internal static class Dialogs
{
    private static Form Create(IWin32Window owner, string title, int height, out ModernButton ok)
    {
        var form = new Form
        {
            Text = title, AutoScaleMode = AutoScaleMode.None,
            ClientSize = new Size(360, height), Font = new Font("Segoe UI", 10F), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false
        };
        ok = new ModernButton { Text = "Tamam", Bounds = new Rectangle(244, height - 48, 100, 34), DialogResult = DialogResult.OK };
        var cancel = new ModernButton
        {
            Text = "Vazgeç", Variant = ButtonVariant.Secondary, Bounds = new Rectangle(136, height - 48, 100, 34),
            DialogResult = DialogResult.Cancel
        };
        form.Controls.Add(ok);
        form.Controls.Add(cancel);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        return form;
    }

    // Kodla kurulan pencereler 96 DPI ölçüleriyle yazılır; ekran ölçeğine burada büyütülür.
    internal static void ScaleToDpi(Form form, IWin32Window? owner)
    {
        float factor = ((owner as Control)?.DeviceDpi ?? form.DeviceDpi) / 96f;
        form.Scale(new SizeF(factor, factor));
    }

    public static string? Prompt(IWin32Window owner, string title, string value, int maxLength)
    {
        using Form form = Create(owner, title, 110, out _);
        var box = new TextBox { Text = value, MaxLength = maxLength, Bounds = new Rectangle(16, 18, 328, 28) };
        form.Controls.Add(box);
        form.ActiveControl = box;
        Theme.Apply(form);
        ScaleToDpi(form, owner);
        return form.ShowDialog(owner) == DialogResult.OK ? box.Text.Trim() : null;
    }

    /// <summary>Çoklu seçim. <paramref name="nameLabel"/> verilirse ayrıca bir ad sorulur (grup kurma).</summary>
    public static (string Name, List<string> Selected)? Pick(IWin32Window owner, string title,
        IReadOnlyList<string> items, string? nameLabel = null)
    {
        using Form form = Create(owner, title, 380, out ModernButton ok);
        var name = new TextBox
        {
            Bounds = new Rectangle(16, 16, 328, 28), MaxLength = Protocol.ProtocolRules.MaxGroupNameLength,
            PlaceholderText = nameLabel ?? "", Visible = nameLabel is not null
        };
        int top = nameLabel is null ? 16 : 54;
        var list = new CheckedListBox
        {
            Bounds = new Rectangle(16, top, 328, 316 - top), CheckOnClick = true,
            BorderStyle = BorderStyle.None, IntegralHeight = false
        };
        list.Items.AddRange(items.Cast<object>().ToArray());
        form.Controls.Add(name);
        form.Controls.Add(list);
        Theme.Apply(form);
        ScaleToDpi(form, owner);
        list.BackColor = Theme.Raised;
        list.ForeColor = Theme.Text;
        Theme.UseDarkScrollBars(list);

        void Validate() => ok.Enabled = list.CheckedItems.Count > 0 && (nameLabel is null || name.Text.Trim().Length > 0);
        list.ItemCheck += (_, _) => form.BeginInvoke(Validate);
        name.TextChanged += (_, _) => Validate();
        form.Shown += (_, _) => Validate();

        return form.ShowDialog(owner) == DialogResult.OK
            ? (name.Text.Trim(), list.CheckedItems.Cast<string>().ToList())
            : null;
    }

    /// <summary>İndirilen görseli uygulama içinde gösterir.</summary>
    public static void ShowImage(IWin32Window owner, string path, string title, Action save)
    {
        Image image;
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var source = Image.FromStream(stream);
            image = new Bitmap(source);
        }
        catch (Exception)
        {
            MessageBox.Show(owner, "Görsel açılamadı.", title);
            return;
        }

        using (image)
        {
            using var form = new Form
            {
                Text = title, ClientSize = new Size(900, 650), StartPosition = FormStartPosition.CenterParent,
                KeyPreview = true, ShowInTaskbar = false
            };
            var picture = new PictureBox { Dock = DockStyle.Fill, Image = image, SizeMode = PictureBoxSizeMode.Zoom };
            var button = new ModernButton { Text = "Farklı kaydet", Icon = Icons.Save, Dock = DockStyle.Bottom, Height = 48 };
            button.Click += (_, _) => save();
            form.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) form.Close(); };
            form.Controls.Add(picture);
            form.Controls.Add(button);
            Theme.Apply(form);
            form.ShowDialog(owner);
        }
    }
}
