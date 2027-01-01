using System.Text.Json;
using Registration.Contracts.Events;

namespace Registration.Api.Models;

public sealed class OutboxMessage
{
    public long Id { get; set; }

    public Guid EventId { get; set; }

    public string EventType { get; set; } = "";

    public string Payload { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PublishedAt { get; set; }

    public int Attempts { get; set; }

    public DateTime? LastAttemptAt { get; set; }

    public static OutboxMessage Create(
        RegistrationEvent registrationEvent)
    {
        return new OutboxMessage
        {
            EventId = registrationEvent.EventId,
            EventType = registrationEvent.EventType,
            Payload = JsonSerializer.Serialize(
                registrationEvent),
            CreatedAt = registrationEvent.OccurredAt,
            Attempts = 0
        };
    }
}