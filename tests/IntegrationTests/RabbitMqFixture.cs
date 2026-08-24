using EventApp.Contracts.Configuration;
using Testcontainers.RabbitMq;

namespace IntegrationTests;

public class RabbitMqFixture : IAsyncLifetime
{
    private readonly RabbitMqContainer _container = new RabbitMqBuilder("rabbitmq:3-management-alpine")
        .Build();

    public string HostName => _container.Hostname;
    public int Port => _container.GetMappedPublicPort(5672);

    public RabbitMqOptions CreateOptions() => new()
    {
        HostName = HostName,
        Port = Port,
        UserName = "guest",
        Password = "guest"
    };

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
