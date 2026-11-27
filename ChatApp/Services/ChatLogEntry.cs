namespace YMH219.ChatApp.Services;

public enum LogKind
{
    Info,
    Message,
    Private,
    System,
    Error
}

/// <summary>Ekranda gösterilen ve dışa aktarılan tek kayıt.</summary>
public sealed record ChatLogEntry(DateTime Time, LogKind Kind, string Sender, string Target, string Text);
