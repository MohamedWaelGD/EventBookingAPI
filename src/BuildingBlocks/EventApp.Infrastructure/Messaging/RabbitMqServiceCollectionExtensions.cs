using EventApp.Contracts.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventApp.Infrastructure.Messaging;

public static class RabbitMqServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<RabbitMqConnectionFactory>();
        services.AddSingleton<IMessagePublisher, RabbitMqPublisher>();

        return services;
    }

    public static async Task InitializeRabbitMqAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var connectionFactory = scope.ServiceProvider.GetRequiredService<RabbitMqConnectionFactory>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<RabbitMqConnectionFactory>>();

        try
        {
            var connection = await connectionFactory.GetConnectionAsync();
            var channel = await connection.CreateChannelAsync();
            await RabbitMqTopology.DeclareAsync(channel);
            await channel.DisposeAsync();
            logger.LogInformation("RabbitMQ topology declared successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to initialize RabbitMQ topology");
        }
    }
}
