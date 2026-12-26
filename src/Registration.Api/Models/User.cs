using System.Text.Json.Serialization;

namespace Registration.Api.Models;

public class User
{
    public int Id { get; set; }

    public string Username { get; set; } = "";

    [JsonIgnore]
    public string PasswordHash { get; set; } = "";

    public string Role { get; set; } = "Student";

    public int? StudentId { get; set; }

    public Student? Student { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}