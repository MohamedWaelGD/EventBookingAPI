using Bookings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence.Configurations;

public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("InboxMessages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ConsumerName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(m => m.MessageId)
            .IsRequired();

        builder.Property(m => m.EventType)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(m => m.ReceivedAt)
            .IsRequired();

        builder.HasIndex(m => new { m.ConsumerName, m.MessageId })
            .IsUnique();
    }
}
