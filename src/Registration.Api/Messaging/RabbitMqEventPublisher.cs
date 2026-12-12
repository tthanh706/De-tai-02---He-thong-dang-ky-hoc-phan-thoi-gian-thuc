using System.Text.Json;
using RabbitMQ.Client;
using Registration.Contracts.Events;
using Registration.Contracts.Messaging;

namespace Registration.Api.Messaging;

public sealed class RabbitMqEventPublisher : IEventPublisher
{
    private readonly ConnectionFactory _factory;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(
        IConfiguration configuration,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _logger = logger;

        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"]!,
            Port = configuration.GetValue<int>("RabbitMQ:Port"),
            UserName = configuration["RabbitMQ:UserName"]!,
            Password = configuration["RabbitMQ:Password"]!,
            VirtualHost = configuration["RabbitMQ:VirtualHost"]!,
            AutomaticRecoveryEnabled = true
        };
    }

    // Khai bao Exchange, Queue va Binding
    private static async Task DeclareTopologyAsync(
        IChannel channel,
        CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqTopology.ExchangeName,
            type: RabbitMqTopology.ExchangeType,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        string[] queues =
        {
            RabbitMqTopology.AuditQueue,
            RabbitMqTopology.NotificationQueue
        };

        foreach (var queue in queues)
        {
            await channel.QueueDeclareAsync(
                queue: queue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(
                queue: queue,
                exchange: RabbitMqTopology.ExchangeName,
                routingKey: RabbitMqTopology.BindingKey,
                cancellationToken: cancellationToken);
        }
    }

    // Khoi tao Exchange va Queue
    public async Task InitializeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var connection =
            await _factory.CreateConnectionAsync(
                cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        await DeclareTopologyAsync(
            channel, cancellationToken);

        _logger.LogInformation(
            "RabbitMQ topology initialized successfully");
    }

    // Phat su kien
    public async Task PublishAsync(
        RegistrationEvent registrationEvent,
        CancellationToken cancellationToken = default)
    {
        string routingKey = registrationEvent.EventType switch
        {
            RegistrationEventTypes.Created =>
                RabbitMqTopology.CreatedRoutingKey,

            RegistrationEventTypes.Cancelled =>
                RabbitMqTopology.CancelledRoutingKey,

            _ => throw new ArgumentException(
                "Loai su kien khong hop le")
        };

        // Thiet lap Connection
        await using var connection =
            await _factory.CreateConnectionAsync(
                cancellationToken);

        // Thiet lap Channel co Publisher Confirms
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        await using var channel =
            await connection.CreateChannelAsync(
                channelOptions,
                cancellationToken);

        await DeclareTopologyAsync(
            channel, cancellationToken);

        // Chuyen doi doi tuong thanh JSON UTF-8
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(
            registrationEvent);

        // Thong tin bo sung cua Message
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = registrationEvent.EventId.ToString(),
            Type = registrationEvent.EventType
        };

        // Gui thong diep den RabbitMQ
        await channel.BasicPublishAsync(
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: routingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Published event {EventType}, EventId={EventId}, CourseId={CourseId}",
            registrationEvent.EventType,
            registrationEvent.EventId,
            registrationEvent.CourseId);
    }
}