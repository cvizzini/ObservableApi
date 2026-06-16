var builder = DistributedApplication.CreateBuilder(args);

var repositoryRoot = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", ".."));
var dockerRoot = Path.Combine(repositoryRoot, "docker");
var lokiConfigPath = Path.Combine(dockerRoot, "loki", "loki-config.yaml");
var grafanaConfigPath = Path.Combine(dockerRoot, "grafana", "grafana.ini");
var grafanaProvisioningPath = Path.Combine(dockerRoot, "grafana", "provisioning");
var otelCollectorConfigPath = Path.Combine(builder.AppHostDirectory, "otel-collector-config.yaml");

var loki = builder.AddContainer("loki", "grafana/loki", "3.5.0")
    .WithEndpoint(name: "http", port: 3100, targetPort: 3100)
    .WithBindMount(lokiConfigPath, "/etc/loki/local-config.yaml", isReadOnly: true)
    .WithArgs("-config.file=/etc/loki/local-config.yaml");

var grafana = builder.AddContainer("grafana", "grafana/grafana", "11.1.4")
    .WithEndpoint(name: "http", port: 3000, targetPort: 3000)
    .WithEnvironment("GF_SECURITY_ADMIN_USER", "admin")
    .WithEnvironment("GF_SECURITY_ADMIN_PASSWORD", "admin")
    .WithBindMount(grafanaConfigPath, "/etc/grafana/grafana.ini", isReadOnly: true)
    .WithBindMount(grafanaProvisioningPath, "/etc/grafana/provisioning", isReadOnly: true)
    .WaitFor(loki);

var otelCollector = builder.AddContainer("otel-collector", "otel/opentelemetry-collector-contrib", "0.106.1")
    .WithEndpoint(name: "otlp-grpc", port: 4317, targetPort: 4317)
    .WithEndpoint(name: "otlp-http", port: 4318, targetPort: 4318)
    .WithBindMount(otelCollectorConfigPath, "/etc/otelcol-contrib/config.yaml", isReadOnly: true)
    .WithArgs("--config=/etc/otelcol-contrib/config.yaml")
    .WithEnvironment("LOKI_ENDPOINT", loki.GetEndpoint("http"))
    .WaitFor(loki);

builder.AddProject<Projects.ObservableApi_Api>("observable-api")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", otelCollector.GetEndpoint("otlp-grpc"))
    .WaitFor(otelCollector)
    .WaitFor(grafana);

builder.Build().Run();
