namespace ObservableApi.Api.Endpoints;

public static class PingEndpoint
{
    public static IEndpointRouteBuilder MapPingEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/ping", (ILoggerFactory loggerFactory) =>
            {
                var logger = loggerFactory.CreateLogger("PingEndpoint");
                logger.LogInformation("HTTP ping received");

                return TypedResults.Ok(new PingResponse("pong", DateTimeOffset.UtcNow));
            })
            .WithName("Ping")
            .WithSummary("Simple health-style ping endpoint.")
            .Produces<PingResponse>(StatusCodes.Status200OK);

        return endpoints;
    }
}
