using Bookings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence.Configurations;

public class BookingItemConfiguration : IEntityTypeConfiguration<BookingItem>
{
    public void Configure(EntityTypeBuilder<BookingItem> builder)
    {
        builder.ToTable("BookingItems");

        builder.HasKey(bi => bi.Id);

        builder.Property(bi => bi.UnitPrice)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(bi => new { bi.BookingId, bi.EventSeatId })
            .IsUnique();
    }
}
