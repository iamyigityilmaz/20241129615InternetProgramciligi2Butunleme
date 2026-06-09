using System.ComponentModel.DataAnnotations;

namespace MesajAPI.Models
{
    public class ChatRoom
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string? ImageUrl { get; set; } 
        public bool IsGroup { get; set; }
        public ICollection<ChatRoomMember> Members { get; set; } = new List<ChatRoomMember>();
        public ICollection<Message> Messages { get; set; } = new List<Message>();
    }
}