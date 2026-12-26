using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.EntityFrameworkCore;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using Stocks.QtySync;
using Stocks.Data;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

// No migrations here on purpose: only the API applies them
builder.Services.AddDbContext<StocksDbContext>(options =>
{
    var connectionString = builder.Configuration["DB_CONNECTION_STRING"] ?? throw new InvalidOperationException("Connection string not found.");

    options.UseNpgsql(connectionString);
});

builder.Services.AddExternalApiClient(builder.Configuration);

builder.Build().Run();
