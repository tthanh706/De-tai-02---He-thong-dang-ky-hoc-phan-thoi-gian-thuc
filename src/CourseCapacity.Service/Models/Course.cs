namespace CourseCapacity.Service.Models;

public class Course
{
    public int Id { get; set; }

    public string CourseCode { get; set; } = "";

    public string CourseName { get; set; } = "";

    public string Lecturer { get; set; } = "";

    public int Credits { get; set; }

    public int Capacity { get; set; }

    public int RegisteredCount { get; set; }

    public int RemainingSeats => Capacity - RegisteredCount;
}