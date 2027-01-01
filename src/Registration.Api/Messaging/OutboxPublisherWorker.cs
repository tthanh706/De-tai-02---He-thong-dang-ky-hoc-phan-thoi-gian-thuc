using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Registration.Api.Data;
using Registration.Contracts.Events;

namespace Registration.Api.Messaging;

public sealed class OutboxPublisherWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEventPublisher _publisher;
    private readonly ILogger<OutboxPublisherWorker> _logger;

    public OutboxPublisherWorker(
        IServiceScopeFactory scopeFactory,
        IEventPublisher publisher,
        ILogger<OutboxPublisherWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _publisher = publisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Outbox Publisher Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                bool processed =
                    await PublishNextAsync(stoppingToken);

                if (!processed)
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(1),
                        stoppingToken);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Outbox publishing failed. Retrying in 5 seconds");

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(5),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task<bool> PublishNextAsync(
        CancellationToken stoppingToken)
    {
        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<RegistrationDbContext>();

        // Lay su kien cu nhat chua duoc gui
        var message = await db.OutboxMessages
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.Id)
            .FirstOrDefaultAsync(stoppingToken);

        if (message == null)
        {
            return false;
        }

        // Luu thong tin lan thu gui
        message.Attempts++;
        message.LastAttemptAt = DateTime.UtcNow;

        await db.SaveChangesAsync(stoppingToken);

        var registrationEvent =
            JsonSerializer.Deserialize<RegistrationEvent>(
                message.Payload)
            ?? throw new InvalidOperationException(
                "Invalid outbox payload");

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                stoppingToken);

        timeout.CancelAfter(TimeSpan.FromSeconds(15));

        // Gui su kien den RabbitMQ
        await _publisher.PublishAsync(
            registrationEvent,
            timeout.Token);

        // Danh dau da gui thanh cong
        message.PublishedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(stoppingToken);

        _logger.LogInformation(
            "Outbox event {EventId} published after {Attempts} attempt(s)",
            message.EventId,
            message.Attempts);

        return true;
    }
}