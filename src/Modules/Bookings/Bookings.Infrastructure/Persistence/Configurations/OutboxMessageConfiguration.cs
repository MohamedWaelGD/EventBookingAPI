using Bookings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("OutboxMessages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.EventType)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(m => m.RoutingKey)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(m => m.Payload)
            .IsRequired();

        builder.Property(m => m.MessageId)
            .IsRequired();

        builder.Property(m => m.LastError)
            .HasMaxLength(4000);

        builder.HasIndex(m => m.ProcessedAt);
        builder.HasIndex(m => new { m.ProcessedAt, m.NextAttemptAt })
            .HasFilter("[ProcessedAt] IS NULL");
        builder.HasIndex(m => m.MessageId)
            .IsUnique();
        builder.HasIndex(m => new { m.LeaseToken, m.LeaseExpiresAt })
            .HasFilter("[LeaseToken] IS NOT NULL");
    }
}
