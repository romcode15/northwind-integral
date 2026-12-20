using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NorthwindIntegral.Models;

namespace NorthwindIntegral.Data;

// Migrations from this context manage only the outbox, never the Database First tables.
public sealed class NotificationContext(DbContextOptions<NotificationContext> options) : DbContext(options)
{
    public DbSet<EmailNotification> EmailNotifications => Set<EmailNotification>();
    protected override void OnModelCreating(ModelBuilder builder)
        => builder.ApplyConfiguration(new EmailNotificationConfiguration());
}

public sealed class EmailNotificationConfiguration : IEntityTypeConfiguration<EmailNotification>
{
    public void Configure(EntityTypeBuilder<EmailNotification> entity)
    {
        entity.ToTable("EmailNotifications");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.EventKey).HasMaxLength(160);
        entity.HasIndex(e => e.EventKey).IsUnique();
        entity.Property(e => e.Kind).HasMaxLength(30);
        entity.Property(e => e.Recipient).HasMaxLength(320);
        entity.Property(e => e.Subject).HasMaxLength(200);
        entity.Property(e => e.Status).HasMaxLength(20);
        entity.Property(e => e.LastError).HasMaxLength(100);
        entity.HasIndex(e => new { e.Status, e.NextAttemptAtUtc });
    }
}
