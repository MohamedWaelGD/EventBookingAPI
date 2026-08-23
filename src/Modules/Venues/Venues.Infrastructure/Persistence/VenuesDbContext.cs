using Microsoft.EntityFrameworkCore;
using Venues.Domain.Entities;

namespace Venues.Infrastructure.Persistence;

public class VenuesDbContext : DbContext
{
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Seat> Seats => Set<Seat>();

    public VenuesDbContext(DbContextOptions<VenuesDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("venues");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VenuesDbContext).Assembly);
    }
}
