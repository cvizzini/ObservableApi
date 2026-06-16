namespace ObservableApi.Api;

public sealed record PingResponse(string Message, DateTimeOffset Utc);
