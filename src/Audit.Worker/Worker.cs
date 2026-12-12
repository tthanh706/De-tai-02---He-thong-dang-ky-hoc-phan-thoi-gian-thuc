using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Registration.Contracts.Events;
using Registration.Contracts.Messaging;
using Audit.Worker.Data;

namespace Audit.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly AuditRepository _repository;
    private readonly ConnectionFactory _factory;

    public Worker(
        ILogger<Worker> logger,
        IConfiguration configuration,
        AuditRepository repository)
    {
        _logger = logger;
        _repository = repository;

        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"]!,
            Port = configuration.GetValue<int>("RabbitMQ:Port"),
            UserName = configuration["RabbitMQ:UserName"]!,
            Password = configuration["RabbitMQ:Password"]!,
            VirtualHost = configuration["RabbitMQ:VirtualHost"]!,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "RabbitMQ connection failed. Retrying...");

                await Task.Delay(
                    TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(
        CancellationToken stoppingToken)
    {
        // Tao Connection
        await using var connection =
            await _factory.CreateConnectionAsync(stoppingToken);

        // Tao Channel
        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        // Khai bao Exchange
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqTopology.ExchangeName,
            type: RabbitMqTopology.ExchangeType,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Khai bao Audit Queue
        await channel.QueueDeclareAsync(
            queue: RabbitMqTopology.AuditQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Lien ket Queue voi Exchange
        await channel.QueueBindAsync(
            queue: RabbitMqTopology.AuditQueue,
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: RabbitMqTopology.BindingKey,
            cancellationToken: stoppingToken);

        // Moi lan chi xu ly mot message chua ACK
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        // Tao Consumer bat dong bo
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (sender, ea) =>
        {
            RegistrationEvent? registrationEvent;

            try
            {
                registrationEvent =
                    JsonSerializer.Deserialize<RegistrationEvent>(
                        ea.Body.ToArray());

                if (registrationEvent == null ||
                    registrationEvent.EventId == Guid.Empty ||
                    registrationEvent.RegistrationId <= 0 ||
                    registrationEvent.StudentId <= 0 ||
                    registrationEvent.CourseId <= 0 ||
                    registrationEvent.RemainingSeats < 0 ||
                    registrationEvent.OccurredAt.Kind != DateTimeKind.Utc ||
                    (registrationEvent.EventType
                        != RegistrationEventTypes.Created &&
                     registrationEvent.EventType
                        != RegistrationEventTypes.Cancelled))
                {
                    throw new JsonException(
                        "Invalid registration event");
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex, "Invalid message. Rejecting message.");

                await channel.BasicNackAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    requeue: false);

                return;
            }

            _logger.LogInformation(
                "Received {EventType}, EventId={EventId}",
                registrationEvent.EventType,
                registrationEvent.EventId);

            try
            {
                bool inserted = await _repository.SaveAsync(
                    registrationEvent,
                    stoppingToken);

                if (inserted)
                {
                    _logger.LogInformation(
                        "Audit log saved: {EventId}",
                        registrationEvent.EventId);
                }
                else
                {
                    _logger.LogInformation(
                        "Event already processed: {EventId}",
                        registrationEvent.EventId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Cannot save audit log. Requeue message.");

                if (stoppingToken.IsCancellationRequested)
                {
                    return;
                }

                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    stoppingToken);

                await channel.BasicNackAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    requeue: true);

                return;
            }

            // ACK sau khi luu thanh cong
            await channel.BasicAckAsync(
                deliveryTag: ea.DeliveryTag,
                multiple: false);

            _logger.LogInformation(
                "ACK event {EventId}",
                registrationEvent.EventId);
        };

        // Dang ky nhan message
        await channel.BasicConsumeAsync(
            queue: RabbitMqTopology.AuditQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Audit Worker is waiting for messages...");

        await Task.Delay(
            Timeout.Infinite, stoppingToken);
    }
}