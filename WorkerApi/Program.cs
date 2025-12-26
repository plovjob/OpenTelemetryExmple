using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;
using WorkerApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var mqConfig = new RabbitMqConfiguration();
builder.Configuration.Bind(mqConfig);
builder.Services.AddSingleton(mqConfig);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("worker"))
        .WithTracing(provider =>
        {
            provider
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource("worker");
            provider.AddOtlpExporter();
        });

builder.Services.AddSingleton(new ActivitySource)

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
