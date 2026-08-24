using Bookings.Application;
using Bookings.Application.Abstractions;
using Bookings.Infrastructure.Persistence;
using Bookings.Infrastructure.Persistence.Queries;
using Bookings.Infrastructure.Persistence.Repositories;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Behaviors;
using EventApp.Infrastructure.Caching;
using EventApp.Infrastructure.Messaging;
using EventApp.SharedKernel;
using EventApp.Workers;
using EventApp.Workers.Consumers;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Payments.Application;
using Payments.Application.Abstractions;
using Payments.Infrastructure.Persistence;
using Payments.Infrastructure.Persistence.Repositories;
using Notifications.Application;
using Notifications.Application.Abstractions;
using Notifications.Infrastructure.Persistence;
using Notifications.Infrastructure.Persistence.Repositories;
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
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "bookings"));
        });

        services.AddDbContext<PaymentsDbContext>((_, options) =>
        {
            var dbOptions = context.Configuration
                .GetSection(DatabaseOptions.SectionName)
                .Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "payments"));
        });

        services.AddDbContext<NotificationsDbContext>((_, options) =>
        {
            var dbOptions = context.Configuration
                .GetSection(DatabaseOptions.SectionName)
                .Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "notifications"));
        });

        services.AddScoped<IBookingEventSeatRepository, BookingEventSeatRepository>();
        services.AddScoped<IBookingsRepository, BookingsRepository>();
        services.AddScoped<IBookingsUnitOfWork, BookingsUnitOfWork>();
        services.AddScoped<Bookings.Application.Abstractions.IOutboxMessageRepository, Bookings.Infrastructure.Persistence.Repositories.OutboxMessageRepository>();
        services.AddScoped<Bookings.Application.Abstractions.IInboxMessageRepository, Bookings.Infrastructure.Persistence.Repositories.InboxMessageRepository>();
        services.AddScoped<IBookingPaymentReader, BookingPaymentReader>();
        services.AddScoped<IBookingPaymentClaimer, BookingPaymentClaimer>();

        services.AddScoped<IPaymentsRepository, PaymentsRepository>();
        services.AddScoped<IPaymentsUnitOfWork, PaymentsUnitOfWork>();
        services.AddScoped<Payments.Application.Abstractions.IOutboxMessageRepository, Payments.Infrastructure.Persistence.Repositories.OutboxMessageRepository>();
        services.AddScoped<Payments.Application.Abstractions.IInboxMessageRepository, Payments.Infrastructure.Persistence.Repositories.InboxMessageRepository>();
        services.AddScoped<IMockPaymentProvider, MockPaymentProvider>();

        services.AddScoped<INotificationsRepository, NotificationsRepository>();
        services.AddScoped<INotificationsUnitOfWork, NotificationsUnitOfWork>();
        services.AddScoped<Notifications.Application.Abstractions.IInboxMessageRepository, Notifications.Infrastructure.Persistence.Repositories.InboxMessageRepository>();

        services.AddSingleton<IDateTimeClock, UtcDateTimeClock>();

        var bookingsAppAssembly = typeof(BookingsApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(bookingsAppAssembly));
        services.AddValidatorsFromAssembly(bookingsAppAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));

        var paymentsAppAssembly = typeof(PaymentsApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(paymentsAppAssembly));
        services.AddValidatorsFromAssembly(paymentsAppAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));

        var notificationsAppAssembly = typeof(NotificationsApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(notificationsAppAssembly));
        services.AddValidatorsFromAssembly(notificationsAppAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));

        services.AddRabbitMqInfrastructure();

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
        services.AddHostedService<BookingsPaymentResultConsumer>();
        services.AddHostedService<NotificationsConsumer>();
        services.AddHostedService<OutboxPublisherWorker>();
    });

    var host = builder.Build();

    await host.Services.InitializeRabbitMqAsync();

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
