using EventApp.Contracts;
using EventApp.Contracts.Configuration;
using Events.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Events.Api;

public class EventsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddDbContext<EventsDbContext>((sp, options) =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var dbOptions = config.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()!;
            options.UseSqlServer(dbOptions.ConnectionString);
        });
    }

    public void ConfigureApp(WebApplication app)
    {
        // Events middleware/endpoints will be configured here in Phase 4
    }
}
