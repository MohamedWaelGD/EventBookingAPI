using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Events.Api.Endpoints;
using Events.Application;
using Events.Application.Abstractions;
using Events.Infrastructure.Persistence;
using Events.Infrastructure.Persistence.Repositories;
using Events.Infrastructure.Persistence.Queries;

namespace Events.Api;

public class EventsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<EventsDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "events"));
        });

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IEventsUnitOfWork, EventsUnitOfWork>();
        services.AddScoped<EventSearchService>();
        services.AddScoped<EventQueryService>();

        var applicationAssembly = typeof(EventsApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(applicationAssembly));
        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));
    }

    public void ConfigureApp(WebApplication app)
    {
        app.MapEventEndpoints();
    }
}
