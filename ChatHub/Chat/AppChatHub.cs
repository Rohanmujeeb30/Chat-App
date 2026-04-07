using Microsoft.AspNetCore.SignalR;

namespace ChatHub.Hubs
{
    public class AppChatHub : Hub
    {
        // ✅ 1. Send message to ALL connected clients
        public async Task SendMessage(string user, string message)
        {
            await Clients.All.SendAsync("ReceiveMessage", user, message);
        }

        // ✅ 2. Send message to a SPECIFIC user by connection ID
        public async Task SendPrivateMessage(string connectionId, string user, string message)
        {
            await Clients.Client(connectionId).SendAsync("ReceiveMessage", user, message);
        }

        // ✅ 3. Join a group / chat room
        public async Task JoinRoom(string roomName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, roomName);
            await Clients.Group(roomName).SendAsync("ReceiveMessage", "System", $"{Context.ConnectionId} joined {roomName}");
        }

        // ✅ 4. Leave a group / chat room
        public async Task LeaveRoom(string roomName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomName);
            await Clients.Group(roomName).SendAsync("ReceiveMessage", "System", $"{Context.ConnectionId} left {roomName}");
        }

        // ✅ 5. Send message to a specific GROUP / room
        public async Task SendMessageToRoom(string roomName, string user, string message)
        {
            await Clients.Group(roomName).SendAsync("ReceiveMessage", user, message);
        }

        // ✅ 6. Send to everyone EXCEPT the caller
        public async Task Broadcast(string user, string message)
        {
            await Clients.Others.SendAsync("ReceiveMessage", user, message);
        }

        // ✅ 7. Fires automatically when a client CONNECTS
        public override async Task OnConnectedAsync()
        {
            string connectionId = Context.ConnectionId;
            await Clients.Caller.SendAsync("ReceiveMessage", "System", $"✅ Connected! Your ID: {connectionId}");
            await Clients.Others.SendAsync("ReceiveMessage", "System", "🟢 A new user joined.");
            await base.OnConnectedAsync();
        }

        // ✅ 8. Fires automatically when a client DISCONNECTS
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await Clients.Others.SendAsync("ReceiveMessage", "System", "🔴 A user disconnected.");
            await base.OnDisconnectedAsync(exception);
        }
    }
}