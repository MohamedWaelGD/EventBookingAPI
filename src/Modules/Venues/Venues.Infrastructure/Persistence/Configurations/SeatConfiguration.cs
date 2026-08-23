using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Venues.Domain.Entities;

namespace Venues.Infrastructure.Persistence.Configurations;

public class SeatConfiguration : IEntityTypeConfiguration<Seat>
{
    public void Configure(EntityTypeBuilder<Seat> builder)
    {
        builder.ToTable("Seats");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Section)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Row)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(s => s.Number)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(s => s.Category)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(s => s.CreatedAt)
            .IsRequired();

        builder.HasIndex(s => new { s.VenueId, s.Section, s.Row, s.Number })
            .IsUnique();
    }
}
