using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Infrastructure.Persistence;

namespace Notifications.Api;

public class NotificationsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<NotificationsDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString, sqlServerOptions =>
                sqlServerOptions.MigrationsHistoryTable("__EFMigrationsHistory", "notifications"));
        });
    }

    public void ConfigureApp(WebApplication app)
    {
        // Notifications middleware/endpoints will be configured here in Phase 11
    }
}
