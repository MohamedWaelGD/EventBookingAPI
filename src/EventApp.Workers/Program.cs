using Bookings.Application.Abstractions;
using Bookings.Infrastructure.Persistence;
using Bookings.Infrastructure.Persistence.Repositories;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Caching;
using EventApp.SharedKernel;
using EventApp.Workers;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using StackExchange.Redis;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting EventApp Workers");

    var builder = Host.CreateDefaultBuilder(args)
        .UseSerilog((context, loggerConfiguration) =>
        {
            loggerConfiguration
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithProperty("Application", "EventApp")
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}",
                    restrictedToMinimumLevel: LogEventLevel.Information);
        });

    builder.ConfigureServices((context, services) =>
    {
        services.Configure<DatabaseOptions>(
            context.Configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<RedisOptions>(
            context.Configuration.GetSection(RedisOptions.SectionName));
        services.Configure<RabbitMqOptions>(
            context.Configuration.GetSection(RabbitMqOptions.SectionName));
        services.Configure<BookingOptions>(
            context.Configuration.GetSection(BookingOptions.SectionName));

        services.AddDbContext<BookingsDbContext>((_, options) =>
        {
            var dbOptions = context.Configuration
                .GetSection(DatabaseOptions.SectionName)
                .Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString);
        });

        services.AddScoped<IBookingEventSeatRepository, BookingEventSeatRepository>();
        services.AddScoped<IBookingsRepository, BookingsRepository>();
        services.AddScoped<IBookingsUnitOfWork, BookingsUnitOfWork>();
        services.AddSingleton<IDateTimeClock, UtcDateTimeClock>();

        var redisConfig = context.Configuration
            .GetSection(RedisOptions.SectionName)
            .Get<RedisOptions>()!;

        if (!string.IsNullOrWhiteSpace(redisConfig.ConnectionString))
        {
            try
            {
                services.AddSingleton<IConnectionMultiplexer>(
                    ConnectionMultiplexer.Connect(redisConfig.ConnectionString));
            }
            catch
            {
                services.AddSingleton<IConnectionMultiplexer>(default(IConnectionMultiplexer)!);
            }
        }

        services.AddSingleton<IDistributedCache, RedisCacheService>();
        services.AddSingleton<ISeatHoldStore, RedisSeatHoldStore>();

        services.AddHostedService<ExpirationWorker>();
    });

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "EventApp Workers terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
