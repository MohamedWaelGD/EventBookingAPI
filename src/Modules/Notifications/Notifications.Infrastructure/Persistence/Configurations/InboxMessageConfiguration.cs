using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notifications.Domain.Entities;

namespace Notifications.Infrastructure.Persistence.Configurations;

public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("InboxMessages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ConsumerName)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(m => m.MessageId)
            .IsRequired();

        builder.Property(m => m.EventType)
            .IsRequired()
            .HasMaxLength(256);

        builder.HasIndex(m => new { m.ConsumerName, m.MessageId })
            .IsUnique();

        builder.HasIndex(m => m.ProcessedAt);
    }
}
