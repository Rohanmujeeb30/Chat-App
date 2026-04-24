using ChatHub.Models;
using Microsoft.EntityFrameworkCore;

namespace ChatHub.Data;

public class ChatDbContext(DbContextOptions<ChatDbContext> options) : DbContext(options)
{
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.MessageType).HasMaxLength(20);
            entity.Property(message => message.FromUser).HasMaxLength(50);
            entity.Property(message => message.ToUser).HasMaxLength(50);
            entity.Property(message => message.RoomName).HasMaxLength(50);
            entity.Property(message => message.Content).HasMaxLength(2000);
            entity.HasIndex(message => message.MessageType);
            entity.HasIndex(message => message.SentAtUtc);
            entity.HasIndex(message => new { message.FromUser, message.ToUser });
            entity.HasIndex(message => new { message.RoomName, message.SentAtUtc });
        });
    }
}
