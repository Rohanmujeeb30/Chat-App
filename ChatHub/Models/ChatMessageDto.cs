namespace ChatHub.Models;

public class ChatMessageDto
{
    public string User { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Room { get; set; }
    public DateTime SentAtUtc { get; set; }
}
