namespace Registration.Api.Models;

public class Registration
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int CourseId { get; set; }

    public string Status { get; set; } = "Registered";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAt { get; set; }

    public Student Student { get; set; } = null!;

    public Course Course { get; set; } = null!;
}