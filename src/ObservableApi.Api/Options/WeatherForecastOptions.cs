using System.ComponentModel.DataAnnotations;

namespace ObservableApi.Api.Options;

public sealed class WeatherForecastOptions
{
    public const string SectionName = "WeatherForecast";

    [Range(1, 14)]
    public int DaysToGenerate { get; init; } = 5;

    [Range(-100, 99)]
    public int MinTemperatureC { get; init; } = -20;

    [Range(-99, 100)]
    public int MaxTemperatureC { get; init; } = 55;
}
