namespace Registration.Contracts.Events;

public sealed class RegistrationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public string EventType { get; set; } = "";

    public int RegistrationId { get; set; }

    public int StudentId { get; set; }

    public int CourseId { get; set; }

    public int RemainingSeats { get; set; }

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}