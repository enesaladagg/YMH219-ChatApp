namespace YMH219.ChatApp.Protocol;

/// <summary>Mesaj kutusuna yazılan metnin yorumlanmış hâli.</summary>
public sealed record ChatCommand(string? Target, string Text, string? Error = null)
{
    private const string Usage = "Kullanım: /w kullanıcı mesaj";

    /// <summary>"/w ad mesaj" özel mesaj, diğer her şey genel mesajdır.</summary>
    public static ChatCommand Parse(string input)
    {
        string text = input.Trim();
        bool isWhisper = text.Equals("/w", StringComparison.OrdinalIgnoreCase) ||
                         text.StartsWith("/w ", StringComparison.OrdinalIgnoreCase);
        if (!isWhisper)
            return new ChatCommand(null, text);

        string[] parts = text.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length < 3
            ? new ChatCommand(null, string.Empty, Usage)
            : new ChatCommand(parts[1], parts[2].Trim());
    }
}
