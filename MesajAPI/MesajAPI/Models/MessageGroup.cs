namespace MesajAPI.Models
{
    public class MessageGroup
    {
        public int Id { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<UserGroup> UserGroups { get; set; } = new List<UserGroup>();
    }
}