using System.ComponentModel.DataAnnotations;

namespace MesajAPI.Models
{
    public class Message
    {
        [Key]
        public int Id { get; set; }
        public string? Content { get; set; }
        public DateTime SentAt { get; set; } = DateTime.Now;

        public string? FileUrl { get; set; }

        public string? SenderId { get; set; }
        public AppUser? Sender { get; set; }

        public string? ReceiverId { get; set; }
        public AppUser? Receiver { get; set; }

        public int? GroupId { get; set; }

        public int? ChatRoomId { get; set; }
        public ChatRoom? ChatRoom { get; set; }
    }
}