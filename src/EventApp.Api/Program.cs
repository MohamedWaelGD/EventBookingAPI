using Bookings.Infrastructure.Persistence;
using EventApp.Api.Seeding;
using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Observability.Logging;
using Events.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Venues.Infrastructure.Persistence;
using Identity.Api;
using Events.Api;
using Venues.Api;
using Bookings.Api;
using Payments.Api;
using Notifications.Api;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting EventApp API");

    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseAppSerilog();

    builder.Services.AddControllers();
    builder.Services.AddHealthChecks();

    builder.Services.AddOpenApi();

    builder.Services.Configure<DatabaseOptions>(
        builder.Configuration.GetSection(DatabaseOptions.SectionName));
    builder.Services.Configure<RedisOptions>(
        builder.Configuration.GetSection(RedisOptions.SectionName));
    builder.Services.Configure<RabbitMqOptions>(
        builder.Configuration.GetSection(RabbitMqOptions.SectionName));
    builder.Services.Configure<JwtOptions>(
        builder.Configuration.GetSection(JwtOptions.SectionName));

    IModule[] modules =
    [
        new IdentityModule(),
        new EventsModule(),
        new VenuesModule(),
        new BookingsModule(),
        new PaymentsModule(),
        new NotificationsModule(),
    ];

    foreach (var module in modules)
    {
        module.RegisterServices(builder.Services);
    }

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        using var scope = app.Services.CreateScope();
        var venuesDb = scope.ServiceProvider.GetRequiredService<VenuesDbContext>();
        var eventsDb = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
        var bookingsDb = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();
        var identityDb = scope.ServiceProvider.GetRequiredService<Identity.Infrastructure.Persistence.IdentityDbContext>();

        await DevelopmentSeedData.SeedAsync(venuesDb, eventsDb, bookingsDb, identityDb);
    }

    app.UseCorrelationId();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    app.UseHttpsRedirection();

    app.MapControllers();
    app.MapHealthChecks("/healthz");

    foreach (var module in modules)
    {
        module.ConfigureApp(app);
    }

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "EventApp API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
