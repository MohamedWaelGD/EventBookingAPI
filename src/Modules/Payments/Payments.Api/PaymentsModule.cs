using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payments.Infrastructure.Persistence;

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
    }

    public void ConfigureApp(WebApplication app)
    {
        // Payments middleware/endpoints will be configured here in Phase 10
    }
}
