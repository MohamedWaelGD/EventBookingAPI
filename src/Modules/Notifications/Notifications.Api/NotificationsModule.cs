using EventApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Notifications.Api;

public class NotificationsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Notifications module services will be registered here in Phase 11
    }

    public void ConfigureApp(WebApplication app)
    {
        // Notifications middleware/endpoints will be configured here in Phase 11
    }
}
