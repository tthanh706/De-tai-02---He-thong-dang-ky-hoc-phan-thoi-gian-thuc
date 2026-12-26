namespace Registration.Contracts.DTOs;

public sealed class UpdateCourseRequest
{
    public string CourseName { get; set; } = "";

    public string Lecturer { get; set; } = "";

    public int Credits { get; set; }
}