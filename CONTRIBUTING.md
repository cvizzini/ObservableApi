# Contributing to ObservableApi

Thanks for contributing.

## Local setup

1. Install .NET 10 SDK.
2. (Optional) Install Docker Desktop for full observability stack runs.
3. Restore/build from repo root:

```powershell
dotnet restore .\ObservableApi.sln
dotnet build .\ObservableApi.sln
```

## Running locally

### Recommended (Aspire orchestration)

```powershell
dotnet run --project .\src\ObservableApi.AppHost\ObservableApi.AppHost.csproj
```

### API-only mode

```powershell
dotnet run --project .\src\ObservableApi.Api\ObservableApi.Api.csproj
```

## Tests

```powershell
dotnet test .\ObservableApi.sln
```

## Pull request expectations

- Keep changes focused and behavior-safe.
- Update docs when behavior or configuration changes.
- Keep endpoint contracts and configuration override paths clear.
- Ensure build and tests pass before requesting review.

## Style guidance

- Prefer explicit names over clever shorthand.
- Keep small, composable endpoint mapping methods.
- Avoid broad catch-all error handling that hides failures.
