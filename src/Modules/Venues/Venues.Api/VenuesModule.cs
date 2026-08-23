using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Venues.Infrastructure.Persistence;

namespace Venues.Api;

public class VenuesModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<VenuesDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString);
        });
    }

    public void ConfigureApp(WebApplication app)
    {
        // Venues middleware/endpoints will be configured here in Phase 4
    }
}
