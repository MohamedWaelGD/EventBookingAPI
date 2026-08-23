using Bookings.Infrastructure.Persistence;
using EventApp.Contracts;
using EventApp.Contracts.Configuration;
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
            options.UseSqlServer(dbOptions.ConnectionString);
        });
    }

    public void ConfigureApp(WebApplication app)
    {
        // Bookings middleware/endpoints will be configured here in Phase 5
    }
}
