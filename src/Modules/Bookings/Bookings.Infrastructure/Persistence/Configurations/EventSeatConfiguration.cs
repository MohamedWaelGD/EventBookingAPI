using Bookings.Domain.Entities;
using Bookings.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bookings.Infrastructure.Persistence.Configurations;

public class EventSeatConfiguration : IEntityTypeConfiguration<EventSeat>
{
    public void Configure(EntityTypeBuilder<EventSeat> builder)
    {
        builder.ToTable("EventSeats");

        builder.HasKey(es => es.Id);

        builder.Property(es => es.Price)
            .HasColumnType("decimal(18,2)");

        builder.Property(es => es.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(es => es.RowVersion)
            .IsRowVersion();

        builder.HasIndex(es => new { es.EventId, es.SeatId })
            .IsUnique();
    }
}
