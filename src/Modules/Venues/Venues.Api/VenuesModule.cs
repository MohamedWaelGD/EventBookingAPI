using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Venues.Api.Endpoints;
using Venues.Application;
using Venues.Application.Abstractions;
using Venues.Infrastructure.Persistence;
using Venues.Infrastructure.Persistence.Repositories;

namespace Venues.Api;

public class VenuesModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<VenuesDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "venues"));
        });

        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<ISeatRepository, SeatRepository>();
        services.AddScoped<IVenuesUnitOfWork, VenuesUnitOfWork>();

        var applicationAssembly = typeof(VenuesApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(applicationAssembly));
        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));
    }

    public void ConfigureApp(WebApplication app)
    {
        app.MapVenueEndpoints();
    }
}
