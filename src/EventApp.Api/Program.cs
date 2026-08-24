using Bookings.Infrastructure.Persistence;
using EventApp.Api.ExceptionHandling;
using EventApp.Api.Seeding;
using EventApp.Contracts;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Configuration;
using EventApp.Infrastructure.Caching;
using EventApp.Infrastructure.Messaging;
using EventApp.Infrastructure.Observability.Logging;
using Events.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using StackExchange.Redis;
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
    builder.Services.AddProblemDetails();

    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    builder.Services.AddOpenApi(options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            var components = document.Components ??= new OpenApiComponents();
            components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Enter your JWT token"
            };
            return Task.CompletedTask;
        });
    });

    builder.Services.Configure<DatabaseOptions>(
        builder.Configuration.GetSection(DatabaseOptions.SectionName));
    builder.Services.Configure<RedisOptions>(
        builder.Configuration.GetSection(RedisOptions.SectionName));
    builder.Services.Configure<RabbitMqOptions>(
        builder.Configuration.GetSection(RabbitMqOptions.SectionName));
    builder.Services.Configure<JwtOptions>(
        builder.Configuration.GetSection(JwtOptions.SectionName));

    var redisConfig = builder.Configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>()!;
    if (!string.IsNullOrWhiteSpace(redisConfig.ConnectionString))
    {
        try
        {
            builder.Services.AddSingleton<IConnectionMultiplexer>(
                ConnectionMultiplexer.Connect(redisConfig.ConnectionString));
        }
        catch
        {
            builder.Services.AddSingleton<IConnectionMultiplexer>(default(IConnectionMultiplexer)!);
        }
    }

    builder.Services.AddSingleton<IDistributedCache, RedisCacheService>();
    builder.Services.AddSingleton<ISeatHoldStore, RedisSeatHoldStore>();

    builder.Services.AddRabbitMqInfrastructure();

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

    builder.Services.AddScoped<IVenueCatalog, VenueCatalogService>();
    builder.Services.AddScoped<IEventCatalog, EventCatalogService>();
    builder.Services.AddScoped<IEventInventoryReader, EventInventoryReader>();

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
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options =>
        {
            options.AddHttpAuthentication("Bearer", auth =>
            {
                auth.Token = "{token}";
            });
            options.AddPreferredSecuritySchemes("Bearer");
        });
    }

    app.UseHttpsRedirection();

    app.MapControllers();
    app.MapHealthChecks("/healthz");

    foreach (var module in modules)
    {
        module.ConfigureApp(app);
    }

    await app.Services.InitializeRabbitMqAsync();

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
