using ChatHub.Data;
using ChatHub.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ChatHub.Hubs;

public static class UserTracker
{
    public static Dictionary<string, string> OnlineUsers { get; } = new();
}

public class AppChatHub(ChatDbContext dbContext) : Hub
{
    private const int HistoryLimit = 100;

    public async Task RegisterUser(string username)
    {
        UserTracker.OnlineUsers[username] = Context.ConnectionId;

        await Clients.All.SendAsync("UpdateUserList", UserTracker.OnlineUsers.Keys.ToList());
        await Clients.Caller.SendAsync("ReceiveMessage", "System", $"Welcome {username}! You are connected.");
        await Clients.Caller.SendAsync("LoadBroadcastHistory", await GetBroadcastHistory());
    }

    public async Task SendPrivateMessage(string fromUsername, string toUsername, string message)
    {
        var chatMessage = new ChatMessage
        {
            MessageType = "private",
            FromUser = fromUsername,
            ToUser = toUsername,
            Content = message,
            SentAtUtc = DateTime.UtcNow
        };

        dbContext.ChatMessages.Add(chatMessage);
        await dbContext.SaveChangesAsync();

        if (UserTracker.OnlineUsers.TryGetValue(toUsername, out string? toConnectionId))
        {
            await Clients.Client(toConnectionId)
                .SendAsync("ReceivePrivateMessage", fromUsername, message);
        }

        await Clients.Caller
            .SendAsync("ReceivePrivateMessage", $"You -> {toUsername}", message);
    }

    public async Task JoinRoom(string username, string roomName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomName);

        var joinMessage = new ChatMessage
        {
            MessageType = "room",
            FromUser = "System",
            RoomName = roomName,
            Content = $"{username} joined the room.",
            SentAtUtc = DateTime.UtcNow
        };

        dbContext.ChatMessages.Add(joinMessage);
        await dbContext.SaveChangesAsync();

        await Clients.Caller.SendAsync("LoadRoomHistory", roomName, await GetRoomHistory(roomName));
        await Clients.OthersInGroup(roomName)
            .SendAsync("ReceiveRoomMessage", roomName, "System", $"{username} joined the room.");
    }

    public async Task LeaveRoom(string username, string roomName)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomName);

        var leaveMessage = new ChatMessage
        {
            MessageType = "room",
            FromUser = "System",
            RoomName = roomName,
            Content = $"{username} left the room.",
            SentAtUtc = DateTime.UtcNow
        };

        dbContext.ChatMessages.Add(leaveMessage);
        await dbContext.SaveChangesAsync();

        await Clients.Group(roomName)
            .SendAsync("ReceiveRoomMessage", roomName, "System", $"{username} left the room.");
    }

    public async Task SendRoomMessage(string username, string roomName, string message)
    {
        var chatMessage = new ChatMessage
        {
            MessageType = "room",
            FromUser = username,
            RoomName = roomName,
            Content = message,
            SentAtUtc = DateTime.UtcNow
        };

        dbContext.ChatMessages.Add(chatMessage);
        await dbContext.SaveChangesAsync();

        await Clients.Group(roomName)
            .SendAsync("ReceiveRoomMessage", roomName, username, message);
    }

    public async Task SendMessage(string username, string message)
    {
        var chatMessage = new ChatMessage
        {
            MessageType = "broadcast",
            FromUser = username,
            Content = message,
            SentAtUtc = DateTime.UtcNow
        };

        dbContext.ChatMessages.Add(chatMessage);
        await dbContext.SaveChangesAsync();

        await Clients.All.SendAsync("ReceiveMessage", username, message);
    }

    public async Task<List<ChatMessageDto>> GetBroadcastHistory()
    {
        return await dbContext.ChatMessages
            .Where(message => message.MessageType == "broadcast")
            .OrderByDescending(message => message.SentAtUtc)
            .Take(HistoryLimit)
            .OrderBy(message => message.SentAtUtc)
            .Select(message => new ChatMessageDto
            {
                User = message.FromUser,
                Message = message.Content,
                Type = message.FromUser == "System" ? "system" : string.Empty,
                SentAtUtc = message.SentAtUtc
            })
            .ToListAsync();
    }

    public async Task<List<ChatMessageDto>> GetPrivateHistory(string username, string otherUsername)
    {
        return await dbContext.ChatMessages
            .Where(message => message.MessageType == "private"
                && ((message.FromUser == username && message.ToUser == otherUsername)
                    || (message.FromUser == otherUsername && message.ToUser == username)))
            .OrderByDescending(message => message.SentAtUtc)
            .Take(HistoryLimit)
            .OrderBy(message => message.SentAtUtc)
            .Select(message => new ChatMessageDto
            {
                User = message.FromUser == username ? $"You -> {otherUsername}" : message.FromUser,
                Message = message.Content,
                Type = "private",
                SentAtUtc = message.SentAtUtc
            })
            .ToListAsync();
    }

    public async Task<List<ChatMessageDto>> GetRoomHistory(string roomName)
    {
        return await dbContext.ChatMessages
            .Where(message => message.MessageType == "room" && message.RoomName == roomName)
            .OrderByDescending(message => message.SentAtUtc)
            .Take(HistoryLimit)
            .OrderBy(message => message.SentAtUtc)
            .Select(message => new ChatMessageDto
            {
                User = message.FromUser,
                Message = message.Content,
                Type = message.FromUser == "System" ? "system" : "room",
                Room = message.RoomName,
                SentAtUtc = message.SentAtUtc
            })
            .ToListAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var user = UserTracker.OnlineUsers
            .FirstOrDefault(onlineUser => onlineUser.Value == Context.ConnectionId);

        if (user.Key is not null)
        {
            UserTracker.OnlineUsers.Remove(user.Key);
            await Clients.All.SendAsync("UpdateUserList", UserTracker.OnlineUsers.Keys.ToList());
            await Clients.All.SendAsync("ReceiveMessage", "System", $"{user.Key} went offline.");
        }

        await base.OnDisconnectedAsync(exception);
    }
}
