using Bookings.Api.Endpoints;
using Bookings.Application;
using Bookings.Application.Abstractions;
using Bookings.Infrastructure.Persistence;
using Bookings.Infrastructure.Persistence.Queries;
using Bookings.Infrastructure.Persistence.Repositories;
using EventApp.Contracts;
using EventApp.Contracts.Abstractions;
using EventApp.Contracts.Configuration;
using EventApp.SharedKernel;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Api;

public class BookingsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<BookingsDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "bookings"));
        });

        services.Configure<BookingOptions>(
            services.BuildServiceProvider().GetRequiredService<IConfiguration>()
                .GetSection(BookingOptions.SectionName));

        services.AddScoped<IBookingEventSeatRepository, BookingEventSeatRepository>();
        services.AddScoped<IBookingsRepository, BookingsRepository>();
        services.AddScoped<IBookingsUnitOfWork, BookingsUnitOfWork>();
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
        services.AddScoped<IInboxMessageRepository, InboxMessageRepository>();
        services.AddScoped<BookingQueryService>();
        services.AddScoped<IBookingPaymentReader, BookingPaymentReader>();
        services.AddScoped<IBookingPaymentClaimer, BookingPaymentClaimer>();

        services.AddSingleton<IDateTimeClock, UtcDateTimeClock>();

        var applicationAssembly = typeof(BookingsApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(applicationAssembly));
        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));
    }

    public void ConfigureApp(WebApplication app)
    {
        app.MapBookingInventoryEndpoints();
        app.MapBookingEndpoints();
    }
}
