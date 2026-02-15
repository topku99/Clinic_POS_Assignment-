using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace ClinicPOS.API.Services;

public class RabbitMqService : IDisposable
{
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly ILogger<RabbitMqService> _logger;
    private readonly IConfiguration _config;
    private bool _initialized;

    public RabbitMqService(ILogger<RabbitMqService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    public async Task InitializeAsync()
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _config["RabbitMQ:Host"] ?? "rabbitmq",
                Port = int.Parse(_config["RabbitMQ:Port"] ?? "5672"),
                UserName = _config["RabbitMQ:Username"] ?? "guest",
                Password = _config["RabbitMQ:Password"] ?? "guest"
            };

            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(
                exchange: "clinic.events",
                type: ExchangeType.Fanout,
                durable: true);

            _initialized = true;
            _logger.LogInformation("RabbitMQ connection established successfully");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to connect to RabbitMQ. Events will not be published.");
            _initialized = false;
        }
    }

    public void PublishEvent(string eventType, object payload)
    {
        if (!_initialized || _channel == null)
        {
            _logger.LogWarning("RabbitMQ not connected. Skipping event: {EventType}", eventType);
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(payload);
            var body = Encoding.UTF8.GetBytes(json);

            var props = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            _channel.BasicPublishAsync(
                exchange: "clinic.events",
                routingKey: eventType,
                mandatory: false,
                basicProperties: props,
                body: body);

            _logger.LogInformation("Published event {EventType} to RabbitMQ", eventType);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish event {EventType} to RabbitMQ", eventType);
        }
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
