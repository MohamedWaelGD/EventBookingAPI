using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace EventApp.Infrastructure.Observability.Logging;

public static class LoggingExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
    {
        return app.UseMiddleware<CorrelationIdMiddleware>();
    }

    public static async Task FlushLogsAsync(this IHost host)
    {
        await host.StopAsync();
        Log.CloseAndFlush();
    }
}
