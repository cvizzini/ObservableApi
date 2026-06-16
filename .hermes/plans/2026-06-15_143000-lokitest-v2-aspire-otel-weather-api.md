# LokiTest v2 — Aspire-Observable Weather API Implementation Plan

> **For Hermes:** Use subagent-driven-development skill to implement this plan task-by-task.

**Goal:** Transform LokiTest from a simple console ping app into a beginner-friendly, .NET Aspire-orchestrated solution with a Weather API, full OpenTelemetry observability, Grafana/Loki/Docker Compose, and an updated README.

**Architecture:** A .NET Aspire App Host orchestrates an ASP.NET Core Web API (Weather endpoint) and containerized Grafana + Loki + OTel Collector. The API ships traces and metrics via OpenTelemetry SDK to the collector; logs flow through Serilog to Loki. Everything is one `dotnet run` away from working.

**Tech Stack:** .NET 10, ASP.NET Core, .NET Aspire 9.x, OpenTelemetry .NET SDK, Serilog, Grafana, Loki, Docker Compose, OTEL Collector

---

## Current State

- Single console app project at `C:\Source\LokiTest\LokiTest\`
- .NET 10, Serilog → Console + Grafana Loki sink
- `PingBackgroundService` emits "Ping" every 10s
- `LokiJsonTextFormatter` (custom, not wired)
- No API layer, no OpenTelemetry, no Docker, no Aspire

## Target State

```
C:\Source\LokiTest\
├── src/
│   ├── LokiTest.Api/                  # ASP.NET Core Web API (Weather endpoint)
│   ├── LokiTest.AppHost/             # .NET Aspire App Host (orchestrator)
│   └── LokiTest.ServiceDefaults/     # Shared OpenTelemetry + Serilog config
├── docker/
│   ├── docker-compose.yml             # Grafana + Loki + OTel Collector
│   ├── loki/
│   │   └── loki-config.yaml
│   ├── grafana/
│   │   ├── provisioning/
│   │   │   ├── datasources/
│   │   │   │   └── datasources.yaml  # Auto-provision Loki datasource
│   │   │   └── dashboards/
│   │   │       ├── dashboard.yaml    # Dashboard provider config
│   │   │       └── loki-dashboard.json # Pre-built dashboard JSON
│   │   └── grafana.ini
│   └── otel-collector/
│       └── otel-config.yaml
├── LokiTest.sln
├── README.md
└── .gitignore
```

---

## Package Reference Table

| Package | Version | Used In |
|---|---|---|
| `Aspire.Hosting.AppHost` | 9.4.0 | AppHost |
| `Aspire.Hosting` | 9.4.0 | AppHost |
| `Microsoft.Extensions.ServiceDiscovery` | 9.3.1 | ServiceDefaults |
| `OpenTelemetry` | 1.11.2 | ServiceDefaults |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | 1.11.2 | ServiceDefaults |
| `OpenTelemetry.Extensions.Hosting` | 1.11.2 | ServiceDefaults |
| `OpenTelemetry.Instrumentation.AspNetCore` | 1.11.2 | ServiceDefaults |
| `OpenTelemetry.Instrumentation.Http` | 1.11.2 | ServiceDefaults |
| `OpenTelemetry.Instrumentation.Runtime` | 1.11.2 | ServiceDefaults |
| `OpenTelemetry.Exporter.Prometheus.AspNetCore` | 1.11.2-beta.1 | ServiceDefaults |
| `Serilog` | 4.3.1 | Api, ServiceDefaults |
| `Serilog.Extensions.Hosting` | 9.0.0 | Api, ServiceDefaults |
| `Serilog.Settings.Configuration` | 9.0.0 | Api, ServiceDefaults |
| `Serilog.Sinks.Console` | 6.1.1 | Api |
| `Serilog.Sinks.Grafana.Loki` | 9.0.0 | Api |
| `Serilog.Sinks.Http` | 9.2.1 | Api |
| `Microsoft.Extensions.Http.Resilience` | 9.7.0 | ServiceDefaults |
| `Microsoft.Extensions.Http.Diagnostics` | 9.7.0 | ServiceDefaults |

---

## Task Breakdown

### Task 1: Create `src/` directory and move existing project

**Objective:** Restructure the repo so the existing console app lives under `src/`, preparing room for new projects.

**Files:**
- Move: `LokiTest/` → `src/LokiTest/` (this is the old console app, will be replaced in Task 3)
- Modify: `LokiTest.sln` — update project path

**Step 1: Create src directory and move files**

```bash
cd C:/Source/LokiTest
mkdir -p src
git mv LokiTest src/LokiTest
```

**Step 2: Update solution file paths**

Edit `LokiTest.sln` — change the project line from:
```
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "LokiTest", "LokiTest\LokiTest.csproj", "{9318660B-6669-48FB-9F36-23487BE39A9E}"
```
to:
```
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "LokiTest", "src\LokiTest\LokiTest.csproj", "{9318660B-6669-48FB-9F36-23487BE39A9E}"
```

**Step 3: Verify build still works**

```bash
cd C:/Source/LokiTest
dotnet build
```

Expected: Build succeeded, 0 errors

**Step 4: Commit**

```bash
git add -A
git commit -m "refactor: move LokiTest console app into src/ directory"
```

---

### Task 2: Create the `LokiTest.ServiceDefaults` project

**Objective:** Create a shared class library that configures OpenTelemetry (traces, metrics, logs) and Serilog defaults. All service projects reference this for consistent observability.

**Files:**
- Create: `src/LokiTest.ServiceDefaults/LokiTest.ServiceDefaults.csproj`
- Create: `src/LokiTest.ServiceDefaults/Extensions.cs`
- Create: `src/LokiTest.ServiceDefaults/OpenTelemetryExtensions.cs`

**Step 1: Create the project file**

`src/LokiTest.ServiceDefaults/LokiTest.ServiceDefaults.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="OpenTelemetry" Version="1.11.2" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" Version="1.11.2" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="1.11.2" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.11.2" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" Version="1.11.2" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" Version="1.11.2" />
    <PackageReference Include="OpenTelemetry.Exporter.Prometheus.AspNetCore" Version="1.11.2-beta.1" />
    <PackageReference Include="Microsoft.Extensions.Http.Resilience" Version="9.7.0" />
    <PackageReference Include="Microsoft.Extensions.Http.Diagnostics" Version="9.7.0" />
    <PackageReference Include="Microsoft.Extensions.ServiceDiscovery" Version="9.3.1" />
    <PackageReference Include="Serilog" Version="4.3.1" />
    <PackageReference Include="Serilog.Extensions.Hosting" Version="9.0.0" />
    <PackageReference Include="Serilog.Settings.Configuration" Version="9.0.0" />
  </ItemGroup>

</Project>
```

**Step 2: Create the service defaults extension methods**

`src/LokiTest.ServiceDefaults/Extensions.cs`:
```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace LokiTest.ServiceDefaults;

public static class Extensions
{
    public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
    {
        builder.ConfigureOpenTelemetry();
        builder.ConfigureSerilog();
        builder.AddDefaultHealthChecks();

        builder.Services.AddServiceDiscovery();

        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();
            http.AddServiceDiscovery();
        });

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        // Health checks
        app.MapHealthChecks("/health");

        // Prometheus metrics endpoint (for scraping)
        app.MapPrometheusScrapeEndpoint("/metrics");

        return app;
    }

    private static IHostApplicationBuilder ConfigureSerilog(this IHostApplicationBuilder builder)
    {
        builder.Host.UseSerilog((context, _, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("service", "loki-consoleapp");
        });

        return builder;
    }

    private static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder builder)
    {
        builder.Services.AddHealthChecks();
        return builder;
    }
}
```

**Step 3: Create the OpenTelemetry extension methods**

`src/LokiTest.ServiceDefaults/OpenTelemetryExtensions.cs`:
```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace LokiTest.ServiceDefaults;

public static class OpenTelemetryExtensions
{
    public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: builder.Environment.ApplicationName))
            .WithTracing(tracing =>
            {
                // ASP.NET Core instrumentation (incoming requests)
                tracing.AddAspNetCoreInstrumentation();

                // HTTP client instrumentation (outgoing requests)
                tracing.AddHttpClientInstrumentation();

                // Export to OTLP (collector picks this up)
                tracing.AddOtlpExporter();
            })
            .WithMetrics(metrics =>
            {
                // Runtime metrics (GC, thread pool, etc.)
                metrics.AddRuntimeInstrumentation();

                // ASP.NET Core metrics (request rate, duration, errors)
                metrics.AddAspNetCoreInstrumentation();

                // HTTP client metrics
                metrics.AddHttpClientInstrumentation();

                // Prometheus scrape endpoint
                metrics.AddPrometheusExporter();

                // Also export to OTLP
                metrics.AddOtlpExporter();
            });

        return builder;
    }
}
```

**Step 4: Add project to solution**

```bash
cd C:/Source/LokiTest
dotnet sln add src/LokiTest.ServiceDefaults/LokiTest.ServiceDefaults.csproj
```

**Step 5: Verify build**

```bash
cd C:/Source/LokiTest
dotnet build src/LokiTest.ServiceDefaults
```

Expected: Build succeeded, 0 errors

**Step 6: Commit**

```bash
git add -A
git commit -m "feat: add LokiTest.ServiceDefaults with OpenTelemetry + Serilog config"
```

---

### Task 3: Create the `LokiTest.Api` project (Weather API)

**Objective:** Replace the old console app with an ASP.NET Core Web API that exposes a `/weatherforecast` endpoint, wired up with OpenTelemetry and Serilog via ServiceDefaults.

**Files:**
- Create: `src/LokiTest.Api/LokiTest.Api.csproj`
- Create: `src/LokiTest.Api/Program.cs`
- Create: `src/LokiTest.Api/WeatherForecast.cs` (model)
- Create: `src/LokiTest.Api/WeatherForecastEndpoint.cs` (static class with Map method, minimal API style)
- Create: `src/LokiTest.Api/appsettings.json`
- Create: `src/LokiTest.Api/appsettings.Development.json`
- Create: `src/LokiTest.Api/Properties/launchSettings.json`
- Retain: `src/LokiTest/LokiJsonTextFormatter.cs` → copy to `src/LokiTest.Api/`

**Step 1: Create the API project file**

`src/LokiTest.Api/LokiTest.Api.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Serilog" Version="4.3.1" />
    <PackageReference Include="Serilog.Extensions.Hosting" Version="9.0.0" />
    <PackageReference Include="Serilog.Settings.Configuration" Version="9.0.0" />
    <PackageReference Include="Serilog.Sinks.Console" Version="6.1.1" />
    <PackageReference Include="Serilog.Sinks.Grafana.Loki" Version="9.0.0" />
    <PackageReference Include="Serilog.Sinks.Http" Version="9.2.1" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\LokiTest.ServiceDefaults\LokiTest.ServiceDefaults.csproj" />
  </ItemGroup>

</Project>
```

**Step 2: Create the WeatherForecast model**

`src/LokiTest.Api/WeatherForecast.cs`:
```csharp
namespace LokiTest.Api;

public class WeatherForecast
{
    public DateOnly Date { get; set; }
    public int TemperatureC { get; set; }
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
    public string? Summary { get; set; }
}
```

**Step 3: Create the Weather endpoint (minimal API)**

`src/LokiTest.Api/WeatherForecastEndpoint.cs`:
```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace LokiTest.Api;

public static class WeatherForecastEndpoint
{
    private static readonly string[] Summaries =
    [
        "Freezing", "Bracing", "Chilly", "Cool", "Mild",
        "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    ];

    public static RouteGroupBuilder MapWeatherForecastApi(this WebApplication app)
    {
        var group = app.MapGroup("/weatherforecast");

        group.MapGet("/", (ILogger<Program> logger) =>
        {
            logger.LogInformation("Weather forecast requested at {Time}", DateTime.UtcNow);

            var forecast = Enumerable.Range(1, 5)
                .Select(index => new WeatherForecast
                {
                    Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                    TemperatureC = Random.Shared.Next(-20, 55),
                    Summary = Summaries[Random.Shared.Next(Summaries.Length)]
                })
                .ToArray();

            return forecast;
        })
        .WithName("GetWeatherForecast")
        .WithOpenApi();

        return group;
    }
}
```

**Step 4: Create Program.cs**

`src/LokiTest.Api/Program.cs`:
```csharp
using LokiTest.Api;
using LokiTest.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults (OpenTelemetry, Serilog, health checks, service discovery)
builder.AddServiceDefaults();

var app = builder.Build();

// Map default endpoints (health, metrics)
app.MapDefaultEndpoints();

// Map the Weather API
app.MapWeatherForecastApi();

app.Run();
```

**Step 5: Create appsettings.json**

`src/LokiTest.Api/appsettings.json`:
```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.Grafana.Loki" ],
    "MinimumLevel": "Information",
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "GrafanaLoki",
        "Args": {
          "uri": "http://localhost:3100",
          "labels": [
            { "Key": "facility", "Value": "gdev-tracing-consoleapp" },
            { "Key": "service", "Value": "loki-consoleapp" }
          ]
        }
      }
    ],
    "Enrich": [ "FromLogContext" ]
  },
  "OpenTelemetry": {
    "Otlp": {
      "Endpoint": "http://localhost:4317"
    }
  }
}
```

**Step 6: Create appsettings.Development.json**

`src/LokiTest.Api/appsettings.Development.json`:
```json
{
  "Serilog": {
    "MinimumLevel": "Debug"
  }
}
```

**Step 7: Create Properties/launchSettings.json**

`src/LokiTest.Api/Properties/launchSettings.json`:
```json
{
  "profiles": {
    "LokiTest.Api": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "http://localhost:5220",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

**Step 8: Copy LokiJsonTextFormatter into the API**

Copy `src/LokiTest/LokiJsonTextFormatter.cs` to `src/LokiTest.Api/LokiJsonTextFormatter.cs` (unchanged — preserved as a learning reference).

**Step 9: Add project to solution**

```bash
cd C:/Source/LokiTest
dotnet sln add src/LokiTest.Api/LokiTest.Api.csproj
```

**Step 10: Verify build**

```bash
cd C:/Source/LokiTest
dotnet build src/LokiTest.Api
```

Expected: Build succeeded, 0 errors

**Step 11: Commit**

```bash
git add -A
git commit -m "feat: add LokiTest.Api with Weather endpoint, OpenTelemetry, and Serilog"
```

---

### Task 4: Create the `LokiTest.AppHost` project (.NET Aspire orchestrator)

**Objective:** Create the .NET Aspire App Host that orchestrates the API and references the Docker Compose for Grafana/Loki/OTel Collector.

**Files:**
- Create: `src/LokiTest.AppHost/LokiTest.AppHost.csproj`
- Create: `src/LokiTest.AppHost/Program.cs`
- Create: `src/LokiTest.AppHost/appsettings.json`
- Create: `src/LokiTest.AppHost/Properties/launchSettings.json`

**Step 1: Create the AppHost project file**

`src/LokiTest.AppHost/LokiTest.AppHost.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsAspireHost>true</IsAspireHost>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Aspire.Hosting.AppHost" Version="9.4.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\LokiTest.Api\LokiTest.Api.csproj" />
  </ItemGroup>

</Project>
```

**Step 2: Create Program.cs (Aspire orchestration)**

`src/LokiTest.AppHost/Program.cs`:
```csharp
using Projects;

var builder = DistributedApplication.CreateBuilder(args);

// Add the Weather API service
var api = builder.AddProject<LokiTest_Api>("lokitest-api");

// Add Grafana container
var grafana = builder.AddContainer("grafana", "grafana/grafana")
    .WithHttpEndpoint(port: 3000, targetPort: 3000, name: "http")
    .WithBindMount("../docker/grafana/provisioning", "/etc/grafana/provisioning")
    .WithBindMount("../docker/grafana/grafana.ini", "/etc/grafana/grafana.ini")
    .WithEnvironment("GF_SECURITY_ADMIN_USER", "admin")
    .WithEnvironment("GF_SECURITY_ADMIN_PASSWORD", "admin");

// Add Loki container
var loki = builder.AddContainer("loki", "grafana/loki")
    .WithHttpEndpoint(port: 3100, targetPort: 3100, name: "http")
    .WithBindMount("../docker/loki/loki-config.yaml", "/etc/loki/local-config.yaml")
    .WithArgs("-config.file=/etc/loki/local-config.yaml");

// Add OpenTelemetry Collector container
var otelCollector = builder.AddContainer("otel-collector", "otel/opentelemetry-collector-contrib")
    .WithHttpEndpoint(port: 4317, targetPort: 4317, name="grpc")
    .WithHttpEndpoint(port: 4318, targetPort: 4318, name="http")
    .WithHttpEndpoint(port: 8889, targetPort: 8889, name="metrics")
    .WithBindMount("../docker/otel-collector/otel-config.yaml", "/etc/otelcol-contrib/config.yaml");

builder.Build().Run();
```

**Step 3: Create appsettings.json**

`src/LokiTest.AppHost/appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.Hosting.Lifetime": "Information"
    }
  }
}
```

**Step 4: Create Properties/launchSettings.json**

`src/LokiTest.AppHost/Properties/launchSettings.json`:
```json
{
  "profiles": {
    "LokiTest.AppHost": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "http://localhost:15000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development",
        "DOTNET_DASHBOARD_OTLP_ENDPOINT_URL": "http://localhost:4317"
      }
    }
  }
}
```

**Step 5: Add project to solution**

```bash
cd C:/Source/LokiTest
dotnet sln add src/LokiTest.AppHost/LokiTest.AppHost.csproj
```

**Step 6: Verify build**

```bash
cd C:/Source/LokiTest
dotnet build src/LokiTest.AppHost
```

Expected: Build succeeded, 0 errors

**Step 7: Commit**

```bash
git add -A
git commit -m "feat: add LokiTest.AppHost with Aspire orchestration for API, Grafana, Loki, OTel"
```

---

### Task 5: Create Docker Compose and configuration files

**Objective:** Create all Docker configuration files (Loki, Grafana, OTel Collector) so the observability stack can be run standalone (outside Aspire) for maximum beginner flexibility.

**Files:**
- Create: `docker/docker-compose.yml`
- Create: `docker/loki/loki-config.yaml`
- Create: `docker/grafana/grafana.ini`
- Create: `docker/grafana/provisioning/datasources/datasources.yaml`
- Create: `docker/grafana/provisioning/dashboards/dashboard.yaml`
- Create: `docker/grafana/provisioning/dashboards/loki-dashboard.json`
- Create: `docker/otel-collector/otel-config.yaml`

**Step 1: Create the docker-compose.yml**

`docker/docker-compose.yml`:
```yaml
services:
  loki:
    image: grafana/loki:latest
    container_name: lokitest-loki
    ports:
      - "3100:3100"
    volumes:
      - ./loki/loki-config.yaml:/etc/loki/local-config.yaml
    command: -config.file=/etc/loki/local-config.yaml
    networks:
      - lokitest

  grafana:
    image: grafana/grafana:latest
    container_name: lokitest-grafana
    ports:
      - "3000:3000"
    environment:
      - GF_SECURITY_ADMIN_USER=admin
      - GF_SECURITY_ADMIN_PASSWORD=admin
    volumes:
      - ./grafana/grafana.ini:/etc/grafana/grafana.ini
      - ./grafana/provisioning:/etc/grafana/provisioning
    depends_on:
      - loki
    networks:
      - lokitest

  otel-collector:
    image: otel/opentelemetry-collector-contrib:latest
    container_name: lokitest-otel-collector
    ports:
      - "4317:4317"   # OTLP gRPC
      - "4318:4318"   # OTLP HTTP
      - "8889:8889"   # Collector Prometheus metrics
    volumes:
      - ./otel-collector/otel-config.yaml:/etc/otelcol-contrib/config.yaml
    depends_on:
      - loki
    networks:
      - lokitest

networks:
  lokitest:
    driver: bridge
```

**Step 2: Create Loki config**

`docker/loki/loki-config.yaml`:
```yaml
auth_enabled: false

server:
  http_listen_port: 3100
  grpc_listen_port: 9096

common:
  instance_addr: 127.0.0.1
  path_prefix: /loki
  storage:
    filesystem:
      chunks_directory: /loki/chunks
      rules_directory: /loki/rules
  replication_factor: 1
  ring:
    kvstore:
      store: inmemory

query_range:
  results_cache:
    cache:
      embedded_cache:
        enabled: true
        max_size_mb: 100

schema_config:
  configs:
    - from: 2020-10-24
      store: tsdb
      object_store: filesystem
      schema: v13
      index:
        prefix: index_
        period: 24h

storage_config:
  filesystem:
    directory: /loki/storage

ruler:
  alertmanager_url: http://localhost:9093

analytics:
  reporting_enabled: false
```

**Step 3: Create Grafana config**

`docker/grafana/grafana.ini`:
```ini
[paths]
data = /var/lib/grafana
logs = /var/log/grafana
plugins = /var/lib/grafana/plugins

[server]
root_url = http://localhost:3000

[security]
admin_user = admin
admin_password = admin

[auth.anonymous]
enabled = true
org_role = Viewer

[logging]
level = info

[users]
default_theme = dark
```

**Step 4: Create Grafana datasource provisioning**

`docker/grafana/provisioning/datasources/datasources.yaml`:
```yaml
apiVersion: 1

datasources:
  - name: Loki
    type: loki
    access: proxy
    url: http://loki:3100
    isDefault: true
    editable: true

  - name: Prometheus
    type: prometheus
    access: proxy
    url: http://otel-collector:8889/metrics
    editable: true
```

**Step 5: Create Grafana dashboard provisioning**

`docker/grafana/provisioning/dashboards/dashboard.yaml`:
```yaml
apiVersion: 1

providers:
  - name: LokiTest Dashboards
    orgId: 1
    folder: LokiTest
    type: file
    disableDeletion: false
    updateIntervalSeconds: 30
    options:
      path: /etc/grafana/provisioning/dashboards
      foldersFromFilesStructure: true
```

**Step 6: Create the pre-built Loki dashboard**

`docker/grafana/provisioning/dashboards/loki-dashboard.json`:
```json
{
  "annotations": { "list": [] },
  "editable": true,
  "fiscalYearStartMonth": 0,
  "graphTooltip": 0,
  "id": null,
  "links": [],
  "panels": [
    {
      "datasource": { "type": "loki", "uid": "${LOKI_DS}" },
      "gridPos": { "h": 8, "w": 24, "x": 0, "y": 0 },
      "id": 1,
      "options": {
        "dedupStrategy": "none",
        "enableLogDetails": true,
        "prettifyLogMessage": false,
        "showCommonLabels": false,
        "showLabels": false,
        "sortOrder": "Descending",
        "wrapLogMessage": false
      },
      "title": "Application Logs",
      "type": "logs",
      "targets": [
        {
          "datasource": { "type": "loki", "uid": "${LOKI_DS}" },
          "expr": "{service=\"loki-consoleapp\"}",
          "refId": "A"
        }
      ]
    },
    {
      "datasource": { "type": "loki", "uid": "${LOKI_DS}" },
      "gridPos": { "h": 8, "w": 12, "x": 0, "y": 8 },
      "id": 2,
      "title": "Log Rate",
      "type": "timeseries",
      "targets": [
        {
          "datasource": { "type": "loki", "uid": "${LOKI_DS}" },
          "expr": "rate({service=\"loki-consoleapp\"}[5m])",
          "refId": "A"
        }
      ]
    },
    {
      "datasource": { "type": "loki", "uid": "${LOKI_DS}" },
      "gridPos": { "h": 8, "w": 12, "x": 12, "y": 8 },
      "id": 3,
      "title": "Logs by Level",
      "type": "piechart",
      "targets": [
        {
          "datasource": { "type": "loki", "uid": "${LOKI_DS}" },
          "expr": "sum by (level) (rate({service=\"loki-consoleapp\"}[5m]))",
          "refId": "A"
        }
      ]
    }
  ],
  "schemaVersion": 39,
  "tags": ["lokitest", "loki"],
  "templating": {
    "list": [
      {
        "current": { "selected": false, "text": "Loki", "value": "Loki" },
        "hide": 0,
        "name": "LOKI_DS",
        "options": [],
        "query": "loki",
        "type": "datasource"
      }
    ]
  },
  "time": { "from": "now-1h", "to": "now" },
  "title": "LokiTest - Application Observability",
  "uid": "lokitest-dashboard"
}
```

**Step 7: Create the OTel Collector config**

`docker/otel-collector/otel-config.yaml`:
```yaml
receivers:
  otlp:
    protocols:
      grpc:
        endpoint: 0.0.0.0:4317
      http:
        endpoint: 0.0.0.0:4318

processors:
  batch:
    timeout: 5s
    send_batch_size: 1024

exporters:
  # Forward logs to Loki
  loki:
    endpoint: http://loki:3100/loki/api/v1/push
    default_labels:
      exporter: "otel-collector"

  # Forward traces to the collector's own Prometheus metrics
  prometheus:
    endpoint: "0.0.0.0:8889"
    namespace: lokitest

  # Simple logging exporter for debugging
  debug:
    verbosity: detailed

service:
  pipelines:
    traces:
      receivers: [otlp]
      processors: [batch]
      exporters: [debug]
    metrics:
      receivers: [otlp]
      processors: [batch]
      exporters: [prometheus, debug]
    logs:
      receivers: [otlp]
      processors: [batch]
      exporters: [loki, debug]
```

**Step 8: Verify Docker Compose syntax**

```bash
cd C:/Source/LokiTest/docker
docker compose config
```

Expected: valid YAML parsed, no errors

**Step 9: Commit**

```bash
git add -A
git commit -m "feat: add Docker Compose with Grafana, Loki, and OTel Collector"
```

---

### Task 6: Create `.gitignore`

**Objective:** Add a proper .gitignore for .NET 10 / Visual Studio / Docker projects so bin/obj/.vs/Docker volumes aren't tracked.

**Files:**
- Create: `.gitignore`

**Step 1: Create .gitignore**

`.gitignore`:
```
## .NET
bin/
obj/
[Dd]ebug/
[Rr]elease/
x64/
x86/
[Bb]uild/
bld/

## Visual Studio
.vs/
*.user
*.suo
*.userosscache
*.sln.docstates
*.userprefs

## Rider
.idea/

## Docker
docker/loki/data/
docker/grafana/data/

## OS
Thumbs.db
.DS_Store

## Aspire
.aspire/
```

**Step 2: Commit**

```bash
git add -A
git commit -m "chore: add .gitignore for .NET, VS, Docker, and Aspire artifacts"
```

---

### Task 7: Remove the old console app project

**Objective:** The original `LokiTest` console app is superseded by `LokiTest.Api`. Remove it from the solution and filesystem.

**Files:**
- Remove: `src/LokiTest/` (entire directory)

**Step 1: Remove from solution**

```bash
cd C:/Source/LokiTest
dotnet sln remove src/LokiTest/LokiTest.csproj
```

**Step 2: Delete the directory**

```bash
rm -rf src/LokiTest
```

**Step 3: Verify solution builds without the old project**

```bash
cd C:/Source/LokiTest
dotnet build
```

Expected: Build succeeded, only LokiTest.Api, LokiTest.ServiceDefaults, and LokiTest.AppHost built.

**Step 4: Commit**

```bash
git add -A
git commit -m "refactor: remove old LokiTest console app (replaced by LokiTest.Api)"
```

---

### Task 8: Rewrite the README

**Objective:** Update README.md to document the new Aspire-orchestrated, OpenTelemetry-enabled Weather API project with beginner-friendly instructions.

**Files:**
- Overwrite: `README.md`

**Step 1: Write the new README.md**

`README.md`:
```markdown
# 🔭 LokiTest — Observable .NET Weather API

A beginner-friendly .NET 10 project demonstrating **observability best practices** with:
- **.NET Aspire** for service orchestration
- **OpenTelemetry** for traces, metrics, and logs
- **Serilog** → **Grafana Loki** for structured log shipping
- **Grafana** dashboards for visualization
- A simple **Weather Forecast API** as the demo endpoint

> **Goal:** Clone, run, and immediately see your app's logs, traces, and metrics in Grafana.

---

## 📁 Project Structure

```
LokiTest/
├── src/
│   ├── LokiTest.Api/                # ASP.NET Core Web API (Weather endpoint)
│   ├── LokiTest.AppHost/            # .NET Aspire App Host (orchestrator)
│   └── LokiTest.ServiceDefaults/    # Shared OpenTelemetry + Serilog config
├── docker/
│   ├── docker-compose.yml           # Grafana + Loki + OTel Collector
│   ├── loki/loki-config.yaml
│   ├── grafana/
│   │   ├── grafana.ini
│   │   └── provisioning/            # Auto-configured datasources & dashboards
│   └── otel-collector/otel-config.yaml
├── LokiTest.sln
└── README.md
```

## 🛠️ Tech Stack

| Component | Technology |
|---|---|
| Language | C# / .NET 10 |
| API Framework | ASP.NET Core (Minimal APIs) |
| Orchestration | .NET Aspire |
| Traces & Metrics | OpenTelemetry .NET SDK |
| Logging | Serilog → Grafana Loki |
| Log Aggregation | Grafana Loki |
| Visualization | Grafana (pre-provisioned dashboards) |
| Containerization | Docker Compose |

## 🚀 Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for Grafana/Loki/OTel)
- Optional: [Visual Studio 2022 v17.14+](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/)

### Option A: Run with .NET Aspire (Recommended)

Aspire orchestrates the API + Docker containers together:

```bash
# 1. Start the App Host (this launches everything)
dotnet run --project src/LokiTest.AppHost

# 2. The Aspire Dashboard opens at http://localhost:15000
# 3. The Weather API is available at http://localhost:5220
# 4. Grafana is available at http://localhost:3000 (admin/admin)
```

### Option B: Run with Docker Compose (Standalone)

If you want to run just the observability stack separately:

```bash
# 1. Start Grafana, Loki, and the OTel Collector
docker compose -f docker/docker-compose.yml up -d

# 2. Run the API
dotnet run --project src/LokiTest.Api

# 3. Hit the endpoint
curl http://localhost:5220/weatherforecast

# 4. View logs in Grafana: http://localhost:3000
```

### Verify It's Working

1. **Call the API:**
   ```bash
   curl http://localhost:5220/weatherforecast
   ```
   Returns 5 random weather forecasts.

2. **Check health:**
   ```bash
   curl http://localhost:5220/health
   ```

3. **View Prometheus metrics:**
   ```bash
   curl http://localhost:5220/metrics
   ```

4. **Open Grafana:** http://localhost:3000 (admin/admin)
   - Go to **Explore** → Select **Loki** datasource
   - Run: `{service="loki-consoleapp"}`
   - You should see your API log entries!

## 📊 What Gets Observable

The `LokiTest.ServiceDefaults` project automatically wires up:

### Traces (via OpenTelemetry → OTel Collector)
- Every HTTP request to the API
- Every outgoing HTTP call
- Exported via OTLP to the collector on `localhost:4317`

### Metrics (via OpenTelemetry)
- ASP.NET Core request rate, duration, error rate
- HTTP client request metrics
- .NET Runtime metrics (GC, thread pool, memory)
- Exported via OTLP + exposed at `/metrics` for Prometheus scraping

### Logs (via Serilog → Grafana Loki)
- All structured logs from the API
- Shipped directly to Loki on `localhost:3100`
- Enriched with `service` and log context properties

### Health Checks
- `GET /health` — returns app health status

## 🔧 Configuration

### API Settings (`src/LokiTest.Api/appsettings.json`)

```json
{
  "Serilog": {
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "GrafanaLoki",
        "Args": {
          "uri": "http://localhost:3100",
          "labels": [
            { "Key": "facility", "Value": "gdev-tracing-consoleapp" },
            { "Key": "service", "Value": "loki-consoleapp" }
          ]
        }
      }
    ]
  },
  "OpenTelemetry": {
    "Otlp": {
      "Endpoint": "http://localhost:4317"
    }
  }
}
```

### Grafana

- **URL:** http://localhost:3000
- **Credentials:** admin / admin
- **Loki datasource** is auto-provisioned
- **Pre-built dashboard** "LokiTest - Application Observability" is loaded on first start

### OTel Collector

- **gRPC endpoint:** `localhost:4317`
- **HTTP endpoint:** `localhost:4318`
- **Prometheus metrics:** `localhost:8889`
- Config: `docker/otel-collector/otel-config.yaml`

## 📚 Learning Path

New to observability? Here's a recommended learning order:

1. **Run the app** — call `/weatherforecast` and see logs appear in the console
2. **Open Grafana** — query `{service="loki-consoleapp"}` in Explore
3. **Add a log** — add a new `_logger.LogInformation(...)` call in `WeatherForecastEndpoint.cs`, rebuild, and see it in Grafana
4. **Check traces** — in the Aspire Dashboard, click on a trace to see the request lifecycle
5. **Customize** — change the Loki labels in `appsettings.json` and restart to see them in Grafana
6. **Build a dashboard** — edit the pre-provisioned Grafana dashboard or create a new one

## 🧪 Key Files to Explore

| File | What It Does |
|---|---|
| `src/LokiTest.Api/Program.cs` | App startup, wires up ServiceDefaults |
| `src/LokiTest.Api/WeatherForecastEndpoint.cs` | The Weather API endpoint (add logs here!) |
| `src/LokiTest.ServiceDefaults/Extensions.cs` | Central observability wiring (start here!) |
| `src/LokiTest.ServiceDefaults/OpenTelemetryExtensions.cs` | OpenTelemetry traces + metrics config |
| `src/LokiTest.AppHost/Program.cs` | Aspire orchestration (API + containers) |
| `docker/docker-compose.yml` | Standalone observability stack |
| `docker/otel-collector/otel-config.yaml` | OTel Collector pipeline config |

## 🛑 Stopping

- **Aspire:** Press `Ctrl+C` in the terminal running the AppHost
- **Docker Compose:** `docker compose -f docker/docker-compose.yml down`

## 📝 License

This project is provided as-is for learning and demonstration purposes.
```

**Step 2: Verify the README renders correctly by reading it back**

```bash
cat README.md | head -5
```

Expected: Shows the top heading and intro text.

**Step 3: Commit**

```bash
git add -A
git commit -m "docs: rewrite README for Aspire + OpenTelemetry + Docker beginner guide"
```

---

### Task 9: Full solution build verification

**Objective:** Confirm the entire solution builds cleanly end-to-end with all new projects and references.

**Step 1: Clean and build the full solution**

```bash
cd C:/Source/LokiTest
dotnet clean
dotnet build
```

Expected: Build succeeded for all 3 projects (LokiTest.Api, LokiTest.ServiceDefaults, LokiTest.AppHost), 0 errors, 0 warnings.

**Step 2: Verify project references are correct**

```bash
cd C:/Source/LokiTest
dotnet sln list
```

Expected:
```
Project(s)
----------
src\LokiTest.Api\LokiTest.Api.csproj
src\LokiTest.ServiceDefaults\LokiTest.ServiceDefaults.csproj
src\LokiTest.AppHost\LokiTest.AppHost.csproj
```

**Step 3: Commit (if any fixups needed)**

```bash
git add -A
git commit -m "fix: resolve any solution build issues"
```

---

## Risks, Tradeoffs, and Open Questions

### Risks
- **.NET 10 is in preview** — some Aspire/OTel APIs may change before RTM. Pin exact package versions to avoid surprise breaks.
- **OTel Collector `loki` exporter** — the `loki` exporter in the collector config uses the contrib distribution; if the config format changes across versions, the collector may fail to start. Pinned Docker image tags would help (not done here to keep it beginner-simple).
- **Aspire + Docker Desktop** — Aspire uses container runtime; learner must have Docker Desktop running before `dotnet run --project AppHost`.

### Tradeoffs
- **Separate Docker Compose vs. Aspire-only:** Keeping both gives maximum flexibility (Aspire for integrated, Compose for standalone). But it means two config sources to keep in sync. The README should clarify which to use when.
- **Minimal API vs. Controllers:** Minimal APIs are simpler for beginners — less boilerplate, single file per endpoint. Controllers can be added later if the project grows.
- **Console app removal:** The old `PingBackgroundService` is intentionally dropped. It served as proof that Serilog→Loki worked, but the new API's per-request logs are a more realistic and useful demo.

### Open Questions
- [ ] Should we add a `LokiTest.Worker` project (BackgroundService) alongside the API to demonstrate long-running service observability? (Deferred — YAGNI for now.)
- [ ] Should we pin Docker image tags (e.g., `grafana/loki:3.x` vs `latest`)? (Left as `latest` for beginner simplicity; production would pin.)
- [ ] Should the Aspire host use `WithReference()` to inject Loki/OTel URLs into the API at runtime? (Currently uses `appsettings.json` with localhost defaults; Aspire service discovery could replace this — deferred to keep the first version understandable.)
