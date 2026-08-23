using EventApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Events.Api;

public class EventsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Events module services will be registered here in Phase 4
    }

    public void ConfigureApp(WebApplication app)
    {
        // Events middleware/endpoints will be configured here in Phase 4
    }
}
