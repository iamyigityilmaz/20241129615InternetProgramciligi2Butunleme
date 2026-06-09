namespace MesajAPI.Models
{
    public class ChatRoomMember
    {
        public int ChatRoomId { get; set; }
        public ChatRoom ChatRoom { get; set; }

        public string UserId { get; set; }
        public AppUser User { get; set; }

        public string Role { get; set; } = "Uye";
    }
}