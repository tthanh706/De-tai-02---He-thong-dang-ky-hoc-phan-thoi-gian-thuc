namespace Registration.Contracts.DTOs;

public sealed class UpdateStudentRequest
{
    public string FullName { get; set; } = "";

    public string ClassName { get; set; } = "";
}