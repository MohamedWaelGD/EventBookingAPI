using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests;

[Collection("SqlServer")]
public class MigrationTests
{
    private readonly SqlServerFixture _fixture;

    public MigrationTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task IdentityDbContext_CanApplyMigrations()
    {
        using var db = _fixture.CreateIdentityDbContext();
        await db.Database.MigrateAsync();
        Assert.True(await db.Users.AnyAsync());
    }

    [Fact]
    public async Task VenuesDbContext_CanApplyMigrations()
    {
        using var db = _fixture.CreateVenuesDbContext();
        await db.Database.MigrateAsync();
        Assert.True(await db.Venues.AnyAsync());
    }

    [Fact]
    public async Task EventsDbContext_CanApplyMigrations()
    {
        using var db = _fixture.CreateEventsDbContext();
        await db.Database.MigrateAsync();
        Assert.True(await db.Events.AnyAsync());
    }

    [Fact]
    public async Task BookingsDbContext_CanApplyMigrations()
    {
        using var db = _fixture.CreateBookingsDbContext();
        await db.Database.MigrateAsync();
        Assert.True(await db.EventSeats.AnyAsync());
    }

    [Fact]
    public async Task PaymentsDbContext_CanApplyMigrations()
    {
        using var db = _fixture.CreatePaymentsDbContext();
        await db.Database.MigrateAsync();
        Assert.True(await db.Payments.AnyAsync());
    }

    [Fact]
    public async Task NotificationsDbContext_CanApplyMigrations()
    {
        using var db = _fixture.CreateNotificationsDbContext();
        await db.Database.MigrateAsync();
        Assert.True(await db.Notifications.AnyAsync());
    }
}
