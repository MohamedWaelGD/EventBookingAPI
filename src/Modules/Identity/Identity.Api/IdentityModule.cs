using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Api;

public class IdentityModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<IdentityDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString);
        });
    }

    public void ConfigureApp(WebApplication app)
    {
        // Identity middleware/endpoints will be configured here in Phase 3
    }
}
