using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(b => b.TotalAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(b => b.ReservedUntil)
            .IsRequired(false);

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        builder.Property(b => b.UpdatedAt)
            .IsRequired();

        builder.Property(b => b.RowVersion)
            .IsRowVersion();

        builder.HasIndex(b => new { b.UserId, b.CreatedAt });

        builder.HasIndex(b => new { b.EventId, b.Status });

        builder.HasMany(b => b.Items)
            .WithOne()
            .HasForeignKey(i => i.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
