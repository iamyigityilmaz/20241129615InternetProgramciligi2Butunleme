using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MesajAPI.Models;

namespace MesajAPI.Data
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<ChatRoom> ChatRooms { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<MessageGroup> MessageGroups { get; set; }
        public DbSet<UserGroup> UserGroups { get; set; }
        public DbSet<ChatRoomMember> ChatRoomMembers { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<UserGroup>()
                .HasKey(ug => new { ug.UserId, ug.GroupId });

            builder.Entity<UserGroup>()
                .HasOne(ug => ug.User)
                .WithMany()
                .HasForeignKey(ug => ug.UserId);

            builder.Entity<UserGroup>()
                .HasOne(ug => ug.MessageGroup)
                .WithMany(mg => mg.UserGroups)
                .HasForeignKey(ug => ug.GroupId);

            builder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany()
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.ChatRoom)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ChatRoomMember>()
    .HasKey(crm => new { crm.ChatRoomId, crm.UserId });

            builder.Entity<ChatRoomMember>()
                .HasOne(crm => crm.ChatRoom)
                .WithMany(c => c.Members)
                .HasForeignKey(crm => crm.ChatRoomId);

            builder.Entity<ChatRoomMember>()
                .HasOne(crm => crm.User)
                .WithMany()
                .HasForeignKey(crm => crm.UserId);
        }
    }
}