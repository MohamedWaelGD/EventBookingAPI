using Bookings.Infrastructure.Persistence;
using Events.Infrastructure.Persistence;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Notifications.Infrastructure.Persistence;
using Payments.Infrastructure.Persistence;
using Testcontainers.MsSql;
using Venues.Infrastructure.Persistence;

namespace IntegrationTests;

public class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    public IdentityDbContext CreateIdentityDbContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new IdentityDbContext(options);
    }

    public VenuesDbContext CreateVenuesDbContext()
    {
        var options = new DbContextOptionsBuilder<VenuesDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new VenuesDbContext(options);
    }

    public EventsDbContext CreateEventsDbContext()
    {
        var options = new DbContextOptionsBuilder<EventsDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new EventsDbContext(options);
    }

    public BookingsDbContext CreateBookingsDbContext()
    {
        var options = new DbContextOptionsBuilder<BookingsDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new BookingsDbContext(options);
    }

    public PaymentsDbContext CreatePaymentsDbContext()
    {
        var options = new DbContextOptionsBuilder<PaymentsDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new PaymentsDbContext(options);
    }

    public NotificationsDbContext CreateNotificationsDbContext()
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new NotificationsDbContext(options);
    }
}
