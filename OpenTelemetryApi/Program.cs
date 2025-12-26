using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetryApi.Models;
using RabbitMQ.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var mqConfig = new RabbitMqConfiguration();
builder.Configuration.Bind(mqConfig);
builder.Services.AddSingleton(mqConfig);

builder.Services.AddCors(o => o.AddPolicy("AllowAllPolicy", builder =>
{
    builder.AllowAnyOrigin()
           .AllowAnyMethod()
           .AllowAnyHeader();
}));

builder.Services.AddSingleton(new ConnectionFactory()
{
    HostName = builder.Configuration["RabbitMq:HostName"]!,
    Port = builder.Configuration.GetValue<int>("RabbitMq:Port")!,
    UserName = builder.Configuration["RabbitMq:UserName"]!,
    Password = builder.Configuration["RabbitMq:Password"]!,
    VirtualHost = builder.Configuration["RabbitMq:VirtualHost"]!
});

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("caller"))
    .WithTracing(provider =>
    {
        provider
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation();
        provider.AddOtlpExporter();
    });

builder.Services.AddHttpClient("ReceiveApiUrl", options =>
    options.BaseAddress = new Uri("https://localhost:7146"));

var app = builder.Build();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
