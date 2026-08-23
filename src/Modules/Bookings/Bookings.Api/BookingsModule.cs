using EventApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Bookings.Api;

public class BookingsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Bookings module services will be registered here in Phase 5
    }

    public void ConfigureApp(WebApplication app)
    {
        // Bookings middleware/endpoints will be configured here in Phase 5
    }
}
