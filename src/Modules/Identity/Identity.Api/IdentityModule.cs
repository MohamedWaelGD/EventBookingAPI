using EventApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Api;

public class IdentityModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Identity module services will be registered here in Phase 3
    }

    public void ConfigureApp(WebApplication app)
    {
        // Identity middleware/endpoints will be configured here in Phase 3
    }
}
