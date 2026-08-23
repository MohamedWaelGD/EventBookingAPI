using EventApp.Contracts.Configuration;
using Serilog;
using Serilog.Events;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting EventApp Workers");

    var builder = Host.CreateDefaultBuilder(args)
        .UseSerilog((context, loggerConfiguration) =>
        {
            loggerConfiguration
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithProperty("Application", "EventApp")
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz}] [{Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}",
                    restrictedToMinimumLevel: LogEventLevel.Information);
        });

    builder.ConfigureServices((context, services) =>
    {
        services.Configure<DatabaseOptions>(
            context.Configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<RedisOptions>(
            context.Configuration.GetSection(RedisOptions.SectionName));
        services.Configure<RabbitMqOptions>(
            context.Configuration.GetSection(RabbitMqOptions.SectionName));
    });

    var host = builder.Build();
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "EventApp Workers terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
