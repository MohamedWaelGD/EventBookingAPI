using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace EventApp.Contracts;

public interface IModule
{
    void RegisterServices(IServiceCollection services);
    void ConfigureApp(WebApplication app);
}
