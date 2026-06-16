using ObservableApi.Api;
using ObservableApi.Api.Endpoints;
using ObservableApi.Api.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext(), writeToProviders: true);

builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services
    .AddOptions<WeatherForecastOptions>()
    .Bind(builder.Configuration.GetSection(WeatherForecastOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(options => options.MinTemperatureC < options.MaxTemperatureC, "MinTemperatureC must be less than MaxTemperatureC")
    .ValidateOnStart();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapPingEndpoint();
app.MapWeatherForecastEndpoint();

app.MapDefaultEndpoints();

app.Run();

public partial class Program;
