namespace Registration.Contracts.DTOs;

public sealed class CreateCourseRequest
{
    public string CourseCode { get; set; } = "";

    public string CourseName { get; set; } = "";

    public string Lecturer { get; set; } = "";

    public int Credits { get; set; }

    public int Capacity { get; set; }
}