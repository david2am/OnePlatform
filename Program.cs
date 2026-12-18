using System.Text.Json.Serialization;
using OnePlatform.Clearing;
using OnePlatform.Clearing.Payments.Application.Telemetry;

var builder = WebApplication.CreateBuilder(args);

// Application services
builder.Services
    .AddClearingApplication()
    .AddClearingInfrastructure(builder.Configuration);

// Other API services
builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        );
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            JsonIgnoreCondition.WhenWritingNull;
    });

// Shared infrastructure
builder.AddServiceDefaults();
builder.Services
    .AddOpenTelemetry()
    .WithTracing(tracing =>
        tracing.AddSource(PaymentTelemetry.SourceName)
    );

var app = builder.Build();

// Apply database migrations before the application starts.
// This also ensures background services don't access an uninitialized schema.
if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyClearingDatabaseMigrationsAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

app.MapControllers();

app.Run();