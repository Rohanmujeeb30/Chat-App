namespace ChatHub.Models;

public class ChatMessage
{
    public int Id { get; set; }
    public string MessageType { get; set; } = string.Empty;
    public string FromUser { get; set; } = string.Empty;
    public string? ToUser { get; set; }
    public string? RoomName { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; }
}
