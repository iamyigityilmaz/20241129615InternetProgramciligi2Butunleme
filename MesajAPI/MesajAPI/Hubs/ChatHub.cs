using MesajAPI.Data;
using MesajAPI.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace MesajAPI.Hubs
{
    public class ChatHub : Hub
    {
        private readonly AppDbContext _context;

        public ChatHub(AppDbContext context)
        {
            _context = context;
        }

        public override async Task OnConnectedAsync()
        {
            var username = Context.GetHttpContext()?.Request.Query["user"].ToString();
            if (!string.IsNullOrEmpty(username))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, username);
            }
            await base.OnConnectedAsync();
        }

        public async Task JoinRoom(string roomName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, roomName);
        }

        public async Task LeaveRoom(string roomName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomName);
        }

        public async Task SendMessage(string userId, string userName, string target, string message)
        {
            var time = DateTime.Now;
            var timeString = time.ToString("HH:mm");

            var senderUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (senderUser == null) return;

            string displayName = string.IsNullOrWhiteSpace(senderUser.FirstName)
                ? userName
                : $"{senderUser.FirstName} {senderUser.LastName}";

            var groupRoom = await _context.ChatRooms.FirstOrDefaultAsync(r => r.Name == target && r.IsGroup);

            if (groupRoom != null)
            {
                var newMessage = new Message { Content = message, SenderId = userId, ChatRoomId = groupRoom.Id, SentAt = time };
                _context.Messages.Add(newMessage);
                await _context.SaveChangesAsync();

                await Clients.Group(target).SendAsync("ReceiveMessage", userName, displayName, target, message, timeString);
            }
            else
            {
                var targetUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == target);
                if (targetUser == null) return;

                string symmetricRoomName = string.Compare(userName, target) < 0 ? $"{userName}-{target}" : $"{target}-{userName}";

                var privateRoom = await _context.ChatRooms.FirstOrDefaultAsync(r => r.Name == symmetricRoomName);
                if (privateRoom == null)
                {
                    privateRoom = new ChatRoom { Name = symmetricRoomName, IsGroup = false };
                    _context.ChatRooms.Add(privateRoom);
                    await _context.SaveChangesAsync();
                }

                var newMessage = new Message { Content = message, SenderId = userId, ChatRoomId = privateRoom.Id, SentAt = time };
                _context.Messages.Add(newMessage);
                await _context.SaveChangesAsync();

                await Clients.Group(target).SendAsync("ReceiveMessage", userName, displayName, userName, message, timeString);

                await Clients.Group(userName).SendAsync("ReceiveMessage", userName, displayName, target, message, timeString);
            }
        }
    }
}