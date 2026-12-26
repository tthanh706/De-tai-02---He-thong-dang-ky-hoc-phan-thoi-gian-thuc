
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Registration.Contracts.Events;
using Registration.Contracts.Messaging;
using Notification.Service.Hubs;

namespace Notification.Service.Messaging;

public class NotificationConsumer : BackgroundService
{
    private readonly ILogger<NotificationConsumer> _logger;
    private readonly IHubContext<CourseHub> _hubContext;
    private readonly ConnectionFactory _factory;

    public NotificationConsumer(
        ILogger<NotificationConsumer> logger,
        IConfiguration configuration,
        IHubContext<CourseHub> hubContext)
    {
        _logger = logger;
        _hubContext = hubContext;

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

        // Khai bao Topic Exchange
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqTopology.ExchangeName,
            type: RabbitMqTopology.ExchangeType,
            durable: true,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Khai bao Notification Queue
        await channel.QueueDeclareAsync(
            queue: RabbitMqTopology.NotificationQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        // Lien ket Queue voi Exchange
        await channel.QueueBindAsync(
            queue: RabbitMqTopology.NotificationQueue,
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: RabbitMqTopology.BindingKey,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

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
                string groupName =
                    $"course-{registrationEvent.CourseId}";

                // Gui thong bao qua SignalR
                await _hubContext.Clients
                    .Group(groupName)
                    .SendAsync(
                        "CourseUpdated",
                        new
                        {
                            registrationEvent.EventId,
                            registrationEvent.EventType,
                            registrationEvent.CourseId,
                            registrationEvent.RemainingSeats,
                            registrationEvent.OccurredAt
                        },
                        stoppingToken);

                _logger.LogInformation(
                    "SignalR sent to {GroupName}, RemainingSeats={RemainingSeats}",
                    groupName,
                    registrationEvent.RemainingSeats);
                

                // Gui thong bao rieng cho sinh vien

                string studentGroupName =
                    $"student-{registrationEvent.StudentId}";

                await _hubContext.Clients
                    .Group(studentGroupName)
                    .SendAsync(
                        "RegistrationNotification",
                        new
                        {
                            registrationEvent.EventId,
                            registrationEvent.EventType,
                            registrationEvent.RegistrationId,
                            registrationEvent.StudentId,
                            registrationEvent.CourseId,
                            registrationEvent.RemainingSeats,
                            registrationEvent.OccurredAt
                        },
                    stoppingToken);

                _logger.LogInformation(
                    "Personal notification sent to {StudentGroup}",
                    studentGroupName);

            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Cannot send notification. Requeue message.");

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

            // ACK sau khi gui thong bao thanh cong
            await channel.BasicAckAsync(
                deliveryTag: ea.DeliveryTag,
                multiple: false);

            _logger.LogInformation(
                "ACK event {EventId}",
                registrationEvent.EventId);
        };

        await channel.BasicConsumeAsync(
            queue: RabbitMqTopology.NotificationQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Notification Consumer is waiting for messages...");

        await Task.Delay(
            Timeout.Infinite, stoppingToken);
    }
}
