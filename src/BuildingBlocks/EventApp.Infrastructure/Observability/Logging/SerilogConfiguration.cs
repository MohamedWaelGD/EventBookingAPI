using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace EventApp.Infrastructure.Observability.Logging;

public static class SerilogConfiguration
{
    public static IHostBuilder UseAppSerilog(this IHostBuilder hostBuilder, string? module = null)
    {
        hostBuilder.UseSerilog((context, services, loggerConfiguration) =>
        {
            loggerConfiguration
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithProperty("Application", "EventApp");

            if (!string.IsNullOrEmpty(module))
            {
                loggerConfiguration.Enrich.WithProperty("Module", module);
            }

            loggerConfiguration.WriteTo.Console(
                outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}",
                restrictedToMinimumLevel: LogEventLevel.Information);
        });

        return hostBuilder;
    }
}
