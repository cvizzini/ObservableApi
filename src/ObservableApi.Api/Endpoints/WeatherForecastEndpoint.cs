using ObservableApi.Api.Options;
using Microsoft.Extensions.Options;

namespace ObservableApi.Api.Endpoints;

public static class WeatherForecastEndpoint
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild",
        "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    public static IEndpointRouteBuilder MapWeatherForecastEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/weatherforecast", (IOptions<WeatherForecastOptions> options, ILoggerFactory loggerFactory) =>
            {
                var settings = options.Value;
                var logger = loggerFactory.CreateLogger("WeatherForecastEndpoint");

                logger.LogInformation("Generating {Days} weather entries", settings.DaysToGenerate);

                var forecast = Enumerable.Range(1, settings.DaysToGenerate)
                    .Select(index => new WeatherForecast(
                        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(index)),
                        Random.Shared.Next(settings.MinTemperatureC, settings.MaxTemperatureC),
                        Summaries[Random.Shared.Next(Summaries.Length)]))
                    .ToArray();

                return TypedResults.Ok(forecast);
            })
            .WithName("GetWeatherForecast")
            .WithSummary("Gets a configurable weather forecast.")
            .WithDescription("Returns sample weather forecast data for demo and onboarding scenarios.")
            .Produces<WeatherForecast[]>(StatusCodes.Status200OK);

        return endpoints;
    }
}
