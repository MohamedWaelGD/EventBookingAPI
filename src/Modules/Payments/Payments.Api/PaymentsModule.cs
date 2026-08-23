using EventApp.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Payments.Api;

public class PaymentsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Payments module services will be registered here in Phase 10
    }

    public void ConfigureApp(WebApplication app)
    {
        // Payments middleware/endpoints will be configured here in Phase 10
    }
}
