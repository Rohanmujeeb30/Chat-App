using Microsoft.AspNetCore.SignalR;

namespace ChatHub.Hubs
{
    // ✅ Store online users: Username → ConnectionId
    public static class UserTracker
    {
        public static Dictionary<string, string> OnlineUsers = new();
    }

    public class AppChatHub : Hub
    {
        // ──────────────────────────────────────────
        // 1. User registers their name when they connect
        //    This links "Ali" → "abc123" on the server
        // ──────────────────────────────────────────
        public async Task RegisterUser(string username)
        {
            // Save: Ali's ConnectionId is Context.ConnectionId
            UserTracker.OnlineUsers[username] = Context.ConnectionId;

            // Tell everyone the updated online list
            await Clients.All.SendAsync("UpdateUserList", UserTracker.OnlineUsers.Keys.ToList());

            // Welcome the new user
            await Clients.Caller.SendAsync("ReceiveMessage", "System", $"Welcome {username}! You are connected.");
        }

        // ──────────────────────────────────────────
        // 2. PRIVATE message (1-to-1 like WhatsApp)
        //    toUsername = "Sara"
        //    Server looks up Sara's ConnectionId → sends only to her
        // ──────────────────────────────────────────
        public async Task SendPrivateMessage(string fromUsername, string toUsername, string message)
        {
            // Find Sara's ConnectionId from our tracker
            if (UserTracker.OnlineUsers.TryGetValue(toUsername, out string? toConnectionId))
            {
                // Send to Sara ONLY
                await Clients.Client(toConnectionId)
                    .SendAsync("ReceivePrivateMessage", fromUsername, message);

                // Also send back to sender so they see their own message
                await Clients.Caller
                    .SendAsync("ReceivePrivateMessage", $"You → {toUsername}", message);
            }
            else
            {
                await Clients.Caller
                    .SendAsync("ReceiveMessage", "System", $"{toUsername} is not online.");
            }
        }

        // ──────────────────────────────────────────
        // 3. JOIN a group / room (like a WhatsApp group)
        //    roomName = "sports" or "family" etc.
        // ──────────────────────────────────────────
        public async Task JoinRoom(string username, string roomName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, roomName);
            await Clients.Group(roomName)
                .SendAsync("ReceiveRoomMessage", roomName, "System", $"{username} joined the room.");
        }

        // ──────────────────────────────────────────
        // 4. LEAVE a room
        // ──────────────────────────────────────────
        public async Task LeaveRoom(string username, string roomName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomName);
            await Clients.Group(roomName)
                .SendAsync("ReceiveRoomMessage", roomName, "System", $"{username} left the room.");
        }

        // ──────────────────────────────────────────
        // 5. Send message to a GROUP / room
        // ──────────────────────────────────────────
        public async Task SendRoomMessage(string username, string roomName, string message)
        {
            await Clients.Group(roomName)
                .SendAsync("ReceiveRoomMessage", roomName, username, message);
        }

        // ──────────────────────────────────────────
        // 6. BROADCAST — send to everyone
        // ──────────────────────────────────────────
        public async Task SendMessage(string username, string message)
        {
            await Clients.All.SendAsync("ReceiveMessage", username, message);
        }

        // ──────────────────────────────────────────
        // 7. Auto-fires when someone DISCONNECTS
        //    Remove them from the online users list
        // ──────────────────────────────────────────
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            // Find which username owned this ConnectionId
            var user = UserTracker.OnlineUsers
                .FirstOrDefault(u => u.Value == Context.ConnectionId);

            if (user.Key != null)
            {
                UserTracker.OnlineUsers.Remove(user.Key);
                await Clients.All.SendAsync("UpdateUserList", UserTracker.OnlineUsers.Keys.ToList());
                await Clients.All.SendAsync("ReceiveMessage", "System", $"{user.Key} went offline.");
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
