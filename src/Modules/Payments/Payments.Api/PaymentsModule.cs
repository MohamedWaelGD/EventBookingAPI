using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payments.Api.Endpoints;
using Payments.Application;
using Payments.Application.Abstractions;
using Payments.Infrastructure.Persistence;
using Payments.Infrastructure.Persistence.Repositories;

namespace Payments.Api;

public class PaymentsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<PaymentsDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "payments"));
        });

        services.AddScoped<IPaymentsRepository, PaymentsRepository>();
        services.AddScoped<IPaymentsUnitOfWork, PaymentsUnitOfWork>();
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
        services.AddScoped<IInboxMessageRepository, InboxMessageRepository>();
        services.AddScoped<IMockPaymentProvider, MockPaymentProvider>();

        var applicationAssembly = typeof(PaymentsApplicationAssemblyMarker).Assembly;
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(applicationAssembly));
        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(EventApp.Infrastructure.Behaviors.ValidationBehavior<,>));
    }

    public void ConfigureApp(WebApplication app)
    {
        app.MapPaymentEndpoints();
    }
}
