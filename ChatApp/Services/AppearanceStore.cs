using System.Text.Json;
using YMH219.ChatApp.Theming;

namespace YMH219.ChatApp.Services;

/// <summary>Tema, renk paleti ve arka plan seçimini %AppData% altında saklar.</summary>
public static class AppearanceStore
{
    private sealed record Settings(bool Dark, int Accent, WallpaperStyle Wallpaper, string? Image, int Dim);

    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-ChatApp");

    private static string SettingsPath => Path.Combine(Folder, "appearance.json");

    public static void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath) ||
                JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsPath)) is not { } s)
                return;

            Theme.Set(s.Dark, s.Accent);
            Wallpaper.SetDim(s.Dim);
            if (s.Image is not null)
                Wallpaper.TryLoadImage(s.Image);
            Wallpaper.Select(Enum.IsDefined(s.Wallpaper) ? s.Wallpaper : WallpaperStyle.Dots);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Bozuk ayar dosyası: varsayılan görünümle devam edilir.
        }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var settings = new Settings(Theme.IsDark, Theme.AccentIndex, Wallpaper.Style, Wallpaper.ImagePath, Wallpaper.Dim);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Seçilen resmi uygulama klasörüne kopyalar; asıl dosya taşınsa da arka plan kalır.</summary>
    public static bool UseImage(string source)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            string copy = Path.Combine(Folder, "wallpaper" + Path.GetExtension(source).ToLowerInvariant());
            if (!Path.GetFullPath(source).Equals(copy, StringComparison.OrdinalIgnoreCase))
                File.Copy(source, copy, overwrite: true);
            if (!Wallpaper.TryLoadImage(copy))
                return false;
            Wallpaper.Select(WallpaperStyle.Image);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
