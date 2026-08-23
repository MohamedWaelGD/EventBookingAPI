using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace ArchitectureTests;

public class CorrelationIdTests : IAsyncLifetime
{
    private IHost? _host;

    public async Task InitializeAsync()
    {
        _host = await new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder.UseTestServer();
                webBuilder.Configure(app =>
                {
                    app.UseMiddleware<EventApp.Infrastructure.Observability.Logging.CorrelationIdMiddleware>();
                    app.Run(async context =>
                    {
                        await context.Response.WriteAsync("ok");
                    });
                });
            })
            .StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
            await _host.StopAsync();
    }

    [Fact]
    public async Task Adds_CorrelationId_Header_When_None_Provided()
    {
        var client = _host!.GetTestClient();
        var response = await client.GetAsync("/");
        var correlationId = response.Headers.GetValues("X-Correlation-ID").FirstOrDefault();

        Assert.NotNull(correlationId);
        Assert.NotEmpty(correlationId);
    }

    [Fact]
    public async Task Preserves_Incoming_CorrelationId()
    {
        var client = _host!.GetTestClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Correlation-ID", "test-correlation-123");

        var response = await client.SendAsync(request);
        var correlationId = response.Headers.GetValues("X-Correlation-ID").FirstOrDefault();

        Assert.Equal("test-correlation-123", correlationId);
    }

    [Fact]
    public async Task Returns_CorrelationId_In_Response_Header()
    {
        var client = _host!.GetTestClient();
        var response = await client.GetAsync("/");

        Assert.True(response.Headers.Contains("X-Correlation-ID"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
