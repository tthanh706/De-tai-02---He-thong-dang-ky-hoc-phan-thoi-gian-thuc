namespace Registration.Contracts.DTOs;

public sealed class CreateStudentRequest
{
    public string StudentCode { get; set; } = "";

    public string FullName { get; set; } = "";

    public string ClassName { get; set; } = "";

    public string Password { get; set; } = "";
}