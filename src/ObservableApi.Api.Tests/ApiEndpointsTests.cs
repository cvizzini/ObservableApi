using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ObservableApi.Api.Tests;

public sealed class ApiEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
        });
    }

    [Fact]
    public async Task Ping_ReturnsPongPayload()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<PingResponse>();
        Assert.NotNull(payload);
        Assert.Equal("pong", payload.Message);
        Assert.True(payload.Utc <= DateTimeOffset.UtcNow.AddSeconds(2));
    }

    [Fact]
    public async Task WeatherForecast_ReturnsConfiguredCount()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/weatherforecast");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<WeatherForecast[]>();
        Assert.NotNull(payload);
        Assert.Equal(3, payload.Length);
        Assert.All(payload, item => Assert.InRange(item.TemperatureC, -10, 39));
    }
}
