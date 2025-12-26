using Microsoft.AspNetCore.Mvc;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using OpenTelemetryApi.Models;
using RabbitMQ.Client;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace OpenTelemetryApi.Controllers;

[ApiController]
[Route("[controller]")]
public class WeatherForecastController(
    IHttpClientFactory httpClientFactory,
    ConnectionFactory connectionFactory,
    RabbitMqConfiguration rabbitMqConfiguration,
    ILogger<WeatherForecastController> logger) : ControllerBase
{
    private readonly TextMapPropagator _textMapPropagator = Propagators.DefaultTextMapPropagator;

    private static readonly string[] Summaries = new[]
    {
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    };

    [HttpPost]
    public async Task<IActionResult> SendToTheOtherApi([FromBody] WeatherForecast weatherForecast)
    {
        logger.LogInformation("Traceparent: {0}", Activity.Current.Id);
        logger.LogInformation("Tracestate: {0}", Activity.Current.TraceStateString);
        var client = httpClientFactory.CreateClient("ReceiveApiUrl");
        var content = JsonContent.Create(weatherForecast);
        await client.PostAsync("",content);

        return Ok();
    }

    [HttpPost("PublishInQueue")]
    public async Task<IActionResult> PublishInQueueAsync([FromBody] WeatherForecast weatherForecast)
    {
        var message = JsonSerializer.Serialize(weatherForecast);
        var body = Encoding.UTF8.GetBytes(message);
        var traceparent = Activity.Current.Id;
        var tracestate = Activity.Current.TraceStateString;

        logger.LogInformation("Traceparent: {0}", traceparent);
        logger.LogInformation("Tracestate: {0}", tracestate);

        using var connection = await connectionFactory.CreateConnectionAsync();
        using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: rabbitMqConfiguration.QueueName,
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var basicProps = new BasicProperties();

        var contextToInject = Activity.Current.Context;
        _textMapPropagator.Inject(
            new PropagationContext(contextToInject, Baggage.Current),
            basicProps,
            RabbitMqHelper.InjectTraceContextIntoBasicProperties);

        RabbitMqHelper.AddMessagingTags(Activity.Current, rabbitMqConfiguration);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: rabbitMqConfiguration.QueueName,
            mandatory: true,
            basicProperties: basicProps,
            body: body);

        return Ok();
    }
}
