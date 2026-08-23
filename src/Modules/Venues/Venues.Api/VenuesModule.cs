using EventApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Venues.Api;

public class VenuesModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Venues module services will be registered here in Phase 4
    }

    public void ConfigureApp(WebApplication app)
    {
        // Venues middleware/endpoints will be configured here in Phase 4
    }
}
